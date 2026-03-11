using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Options;

public sealed class SpellListService
{
    private readonly Open5eOptions _open5eOptions;
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<SpellListService> _logger;
    private readonly SpellService _spellService;
    private readonly object _sync = new object();
    private Dictionary<string, ClassSpellList> _spellListsByClass;

    public SpellListService(
        IOptions<Open5eOptions> open5eOptions,
        IWebHostEnvironment environment,
        ILogger<SpellListService> logger,
        SpellService spellService)
    {
        _open5eOptions = open5eOptions.Value;
        _environment = environment;
        _logger = logger;
        _spellService = spellService;
        _spellListsByClass = new Dictionary<string, ClassSpellList>(System.StringComparer.OrdinalIgnoreCase);
    }

    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        Dictionary<string, ClassSpellList> loaded = new Dictionary<string, ClassSpellList>(System.StringComparer.OrdinalIgnoreCase);

        using (SqliteConnection con = new SqliteConnection("Data Source=" + GetOpen5eDatabasePath()))
        {
            await con.OpenAsync(cancellationToken);

            using (SqliteCommand cmd = con.CreateCommand())
            {
                cmd.CommandText =
                @"SELECT raw_json
                  FROM open5e_entries
                  WHERE resource_type = 'spelllist'
                  ORDER BY name;";

                using (SqliteDataReader reader = await cmd.ExecuteReaderAsync(cancellationToken))
                {
                    while (await reader.ReadAsync(cancellationToken))
                    {
                        string rawJson = reader.IsDBNull(0) ? "" : reader.GetString(0);
                        if (string.IsNullOrWhiteSpace(rawJson))
                            continue;

                        ClassSpellList item = ParseSpellList(rawJson);
                        if (item != null && !string.IsNullOrWhiteSpace(item.ClassName))
                            loaded[item.ClassName] = item;
                    }
                }
            }
        }

        lock (_sync)
        {
            _spellListsByClass = loaded;
        }

        _logger.LogInformation("Spell lists loaded. Count: {Count}", loaded.Count);
    }

    public SpellListStatus GetStatus()
    {
        Dictionary<string, ClassSpellList> snapshot = GetSnapshot();
        SpellListStatus status = new SpellListStatus();
        status.Classes = snapshot.Keys.OrderBy(x => x).ToList();
        return status;
    }

    public ClassSpellList GetClassSpellList(string className)
    {
        if (string.IsNullOrWhiteSpace(className))
            return null;

        Dictionary<string, ClassSpellList> snapshot = GetSnapshot();
        ClassSpellList result;
        if (snapshot.TryGetValue(className, out result))
            return result;

        return null;
    }

    public List<SpellListItem> GetSpellsForClass(string className, string levelFilter)
    {
        ClassSpellList list = GetClassSpellList(className);
        if (list == null)
            return new List<SpellListItem>();

        List<SpellListItem> results = new List<SpellListItem>();

        for (int i = 0; i < list.SpellSlugs.Count; i++)
        {
            string slug = list.SpellSlugs[i];
            SpellInfo spell = _spellService.GetBySlug(slug);
            if (spell == null)
                continue;

            if (!MatchesLevelFilter(spell, levelFilter))
                continue;

            SpellListItem item = new SpellListItem();
            item.Name = spell.Name;
            item.Slug = spell.Slug;
            item.Level = spell.Level;
            //item.SpellTier = spell.SpellTier;
            item.School = spell.School;
            item.CastingTime = spell.CastingTime;
            item.RangeText = spell.RangeText;
            item.Duration = spell.Duration;
            item.Ritual = spell.Ritual;
            item.Concentration = spell.Concentration;
            results.Add(item);
        }

        return results
            .OrderBy(x => x.Level)
            .ThenBy(x => x.Name)
            .ToList();
    }

    private bool MatchesLevelFilter(SpellInfo spell, string levelFilter)
    {
        if (string.IsNullOrWhiteSpace(levelFilter))
            return true;

        int parsedLevel;
        if (int.TryParse(levelFilter, out parsedLevel))
            return spell.Level == parsedLevel;

        return true;
    }

    private Dictionary<string, ClassSpellList> GetSnapshot()
    {
        lock (_sync)
        {
            return new Dictionary<string, ClassSpellList>(_spellListsByClass, System.StringComparer.OrdinalIgnoreCase);
        }
    }

    private string GetOpen5eDatabasePath()
    {
        if (Path.IsPathRooted(_open5eOptions.DatabasePath))
            return _open5eOptions.DatabasePath;

        return Path.Combine(AppContext.BaseDirectory, _open5eOptions.DatabasePath);
    }

    private ClassSpellList ParseSpellList(string rawJson)
    {
        using (JsonDocument document = JsonDocument.Parse(rawJson))
        {
            JsonElement root = document.RootElement;
            ClassSpellList item = new ClassSpellList();
            item.ClassName = ReadString(root, "name");
            item.Slug = ReadString(root, "slug");
            item.DocumentTitle = ReadString(root, "document__title");

            JsonElement spells;
            if (root.TryGetProperty("spells", out spells) && spells.ValueKind == JsonValueKind.Array)
            {
                foreach (JsonElement s in spells.EnumerateArray())
                {
                    string slug = s.ToString();
                    if (!string.IsNullOrWhiteSpace(slug))
                        item.SpellSlugs.Add(slug);
                }
            }

            return item;
        }
    }

    private static string ReadString(JsonElement element, string propertyName)
    {
        JsonElement property;
        if (!element.TryGetProperty(propertyName, out property))
            return "";

        if (property.ValueKind == JsonValueKind.String)
            return property.GetString() ?? "";

        return property.ToString();
    }
}
