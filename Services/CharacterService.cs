using Microsoft.Data.Sqlite;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;
using System;
using System.Diagnostics;

public sealed class CharacterService
{
    private readonly Open5eOptions _open5eOptions;
    private readonly IWebHostEnvironment _environment;
    private readonly string _characterDbPath;
    private const int SoftCharacterCap = 6;
    private readonly ILogger<CharacterService> _logger;
    public CharacterService(
        IOptions<Open5eOptions> open5eOptions,
        IWebHostEnvironment environment,
        ILogger<CharacterService> logger)
    {
        _logger = logger;
        _open5eOptions = open5eOptions.Value;
        _environment = environment;
        _characterDbPath = Path.Combine(_environment.ContentRootPath, "characters.db");
    }

    public void EnsureDatabase()
    {
        using (SqliteConnection con = new SqliteConnection("Data Source=" + _characterDbPath))
        {
            con.Open();

            using (SqliteCommand cmd = con.CreateCommand())
            {
                cmd.CommandText =
                @"CREATE TABLE IF NOT EXISTS characters (
                    id INTEGER PRIMARY KEY AUTOINCREMENT,
                    username TEXT NOT NULL,
                    character_name TEXT NOT NULL,
                    race_slug TEXT NULL,
                    race_name TEXT NULL,
                    class_slug TEXT NULL,
                    class_name TEXT NULL,
                    stats_json TEXT NULL,
                    feats_json TEXT NULL,
                    created_utc TEXT NOT NULL
                );

                CREATE INDEX IF NOT EXISTS ix_characters_username
                ON characters(username);";
                cmd.ExecuteNonQuery();
            }
        }
    }

    public async Task<List<RaceCarouselItem>> GetRaceCarouselItemsAsync(CancellationToken cancellationToken)
    {
        List<RaceCarouselItem> list = new List<RaceCarouselItem>();

        using (SqliteConnection con = new SqliteConnection("Data Source=" + GetOpen5eDatabasePath()))
        {
            await con.OpenAsync(cancellationToken);

            using (SqliteCommand cmd = con.CreateCommand())
            {
                cmd.CommandText =
                @"SELECT raw_json
                  FROM open5e_entries
                  WHERE resource_type = 'races'
                  ORDER BY name;";

                using (SqliteDataReader reader = await cmd.ExecuteReaderAsync(cancellationToken))
                {
                    while (await reader.ReadAsync(cancellationToken))
                    {
                        string rawJson = reader.IsDBNull(0) ? "" : reader.GetString(0);
                        if (string.IsNullOrWhiteSpace(rawJson))
                            continue;

                        Open5eRace parsed = Open5eRaceParser.ParseFromRawJson(rawJson);
                        Open5eRaceDisplayModel display = Open5eRaceParser.ToDisplayModel(parsed);

                        RaceCarouselItem item = new RaceCarouselItem();
                        item.Name = parsed.Name;
                        item.Slug = parsed.Slug;
                        item.ImageUrl = "/images/races/" + parsed.Slug + ".png";
                        _logger.LogInformation("Race parsed: {Image}", item.ImageUrl);
                        item.Description = display.Description;
                        item.Traits = display.Traits;
                        item.SummaryItems = display.SummaryItems;
                        item.SpeedItems = display.SpeedItems;

                        item.Subraces = new List<SubraceItem>();

                        if (parsed.Subraces != null)
                        {
                            item.Subraces.Add(new SubraceItem { 
                                Name = "None"
                            });
                            for (int i = 0; i < parsed.Subraces.Count; i++)
                            {
                                item.Subraces.Add(new SubraceItem
                                {
                                    Name = parsed.Subraces[i].Name,
                                    Description = parsed.Subraces[i].Description
                                });
                            }
                        }
                        list.Add(item);
                    }
                }
            }
        }

        return list;
    }

    public async Task<int> GetCharacterCountForUserAsync(string username, CancellationToken cancellationToken)
    {
        using (SqliteConnection con = new SqliteConnection("Data Source=" + _characterDbPath))
        {
            await con.OpenAsync(cancellationToken);

            using (SqliteCommand cmd = con.CreateCommand())
            {
                cmd.CommandText = "SELECT COUNT(*) FROM characters WHERE username = $username;";
                cmd.Parameters.AddWithValue("$username", username);

                object result = await cmd.ExecuteScalarAsync(cancellationToken);
                return Convert.ToInt32(result);
            }
        }
    }

    public async Task<bool> IsUnderSoftCapAsync(string username, CancellationToken cancellationToken)
    {
        int count = await GetCharacterCountForUserAsync(username, cancellationToken);
        return count < SoftCharacterCap;
    }

    private string GetOpen5eDatabasePath()
    {
        if (Path.IsPathRooted(_open5eOptions.DatabasePath))
            return _open5eOptions.DatabasePath;

        return Path.Combine(AppContext.BaseDirectory, _open5eOptions.DatabasePath);
    }
    public void EnsureChoiceStateTable()
    {
        using (SqliteConnection con = new SqliteConnection("Data Source=" + _characterDbPath))
        {
            con.Open();

            using (SqliteCommand cmd = con.CreateCommand())
            {
                cmd.CommandText =
                @"CREATE TABLE IF NOT EXISTS character_choice_state (
                    id INTEGER PRIMARY KEY AUTOINCREMENT,
                    username TEXT NOT NULL UNIQUE,
                    race_slug TEXT NULL,
                    race_name TEXT NULL,
                    class_slug TEXT NULL,
                    class_name TEXT NULL,
                    updated_utc TEXT NOT NULL
                );";
                cmd.ExecuteNonQuery();
            }
        }
    }

    public async Task SaveRaceChoiceAsync(string username, string raceSlug, string raceName, CancellationToken cancellationToken)
    {
        using (SqliteConnection con = new SqliteConnection("Data Source=" + _characterDbPath))
        {
            await con.OpenAsync(cancellationToken);

            using (SqliteCommand cmd = con.CreateCommand())
            {
                cmd.CommandText =
                @"INSERT INTO character_choice_state
                    (username, race_slug, race_name, class_slug, class_name, updated_utc)
                  VALUES
                    ($username, $race_slug, $race_name, NULL, NULL, $updated_utc)
                  ON CONFLICT(username) DO UPDATE SET
                    race_slug = excluded.race_slug,
                    race_name = excluded.race_name,
                    updated_utc = excluded.updated_utc;";

                cmd.Parameters.AddWithValue("$username", username);
                cmd.Parameters.AddWithValue("$race_slug", raceSlug ?? "");
                cmd.Parameters.AddWithValue("$race_name", raceName ?? "");
                cmd.Parameters.AddWithValue("$updated_utc", DateTime.UtcNow.ToString("o"));

                await cmd.ExecuteNonQueryAsync(cancellationToken);
            }
        }
    }

    public async Task<CharacterChoiceState> GetChoiceStateAsync(string username, CancellationToken cancellationToken)
    {
        using (SqliteConnection con = new SqliteConnection("Data Source=" + _characterDbPath))
        {
            await con.OpenAsync(cancellationToken);

            using (SqliteCommand cmd = con.CreateCommand())
            {
                cmd.CommandText =
                @"SELECT id, username, race_slug, race_name, class_slug, class_name, updated_utc
                  FROM character_choice_state
                  WHERE username = $username;";
                cmd.Parameters.AddWithValue("$username", username);

                using (SqliteDataReader reader = await cmd.ExecuteReaderAsync(cancellationToken))
                {
                    if (!await reader.ReadAsync(cancellationToken))
                        return null;

                    CharacterChoiceState state = new CharacterChoiceState();
                    state.Id = reader.GetInt32(0);
                    state.Username = reader.IsDBNull(1) ? "" : reader.GetString(1);
                    state.RaceSlug = reader.IsDBNull(2) ? "" : reader.GetString(2);
                    state.RaceName = reader.IsDBNull(3) ? "" : reader.GetString(3);
                    state.ClassSlug = reader.IsDBNull(4) ? "" : reader.GetString(4);
                    state.ClassName = reader.IsDBNull(5) ? "" : reader.GetString(5);
                    state.UpdatedUtc = reader.IsDBNull(6) ? "" : reader.GetString(6);
                    return state;
                }
            }
        }
    }

    public async Task<List<ClassCarouselItem>> GetClassCarouselItemsAsync(CancellationToken cancellationToken)
    {
        List<ClassCarouselItem> list = new List<ClassCarouselItem>();

        using (SqliteConnection con = new SqliteConnection("Data Source=" + GetOpen5eDatabasePath()))
        {
            await con.OpenAsync(cancellationToken);

            using (SqliteCommand cmd = con.CreateCommand())
            {
                cmd.CommandText =
                @"SELECT raw_json
                  FROM open5e_entries
                  WHERE resource_type = 'classes'
                  ORDER BY name;";

                using (SqliteDataReader reader = await cmd.ExecuteReaderAsync(cancellationToken))
                {
                    while (await reader.ReadAsync(cancellationToken))
                    {
                        string rawJson = reader.IsDBNull(0) ? "" : reader.GetString(0);
                        if (string.IsNullOrWhiteSpace(rawJson))
                            continue;

                        Open5eClass parsed = Open5eClassParser.ParseFromRawJson(rawJson);
                        Open5eClassDisplayModel display = Open5eClassParser.ToDisplayModel(parsed);

                        string slug = parsed.Slug;
                        if (string.IsNullOrWhiteSpace(slug))
                            slug = (parsed.Name ?? "").ToLowerInvariant().Replace(" ", "-");

                        ClassCarouselItem item = new ClassCarouselItem();
                        item.Name = parsed.Name;
                        item.Slug = slug;
                        item.ImageUrl = "/images/classes/" + slug + ".png";
                        item.SummaryItems = display.SummaryItems;
                        item.DescriptionSections = display.DescriptionSections;
                        //item.LevelProgression = display.LevelProgression;

                        list.Add(item);
                    }
                }
            }
        }

        return list;
    }
    public async Task SaveClassChoiceAsync(string username, string classSlug, string className, CancellationToken cancellationToken) 
    { 
        using (SqliteConnection con = new SqliteConnection("Data Source=" + _characterDbPath)) 
        { 
            await con.OpenAsync(cancellationToken); 
            using (SqliteCommand cmd = con.CreateCommand()) 
            { 
                cmd.CommandText = @"INSERT INTO character_choice_state (username, race_slug, race_name, class_slug, class_name, updated_utc) VALUES ($username, '', '', $class_slug, $class_name, $updated_utc) ON CONFLICT(username) DO UPDATE SET class_slug = excluded.class_slug, class_name = excluded.class_name, updated_utc = excluded.updated_utc;"; 
                cmd.Parameters.AddWithValue("$username", username); 
                cmd.Parameters.AddWithValue("$class_slug", classSlug ?? ""); 
                cmd.Parameters.AddWithValue("$class_name", className ?? ""); 
                cmd.Parameters.AddWithValue("$updated_utc", DateTime.UtcNow.ToString("o")); 
                await cmd.ExecuteNonQueryAsync(cancellationToken); 
            } 
        } 
    }
}
