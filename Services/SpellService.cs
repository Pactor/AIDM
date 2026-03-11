using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Options;

public sealed class SpellService
{
    private readonly Open5eOptions _open5eOptions;
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<SpellService> _logger;
    private readonly object _sync = new object();
    private List<SpellInfo> _spells;

    public SpellService(
        IOptions<Open5eOptions> open5eOptions,
        IWebHostEnvironment environment,
        ILogger<SpellService> logger)
    {
        _open5eOptions = open5eOptions.Value;
        _environment = environment;
        _logger = logger;
        _spells = new List<SpellInfo>();
    }

    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        List<SpellInfo> loaded = new List<SpellInfo>();

        using (SqliteConnection con = new SqliteConnection("Data Source=" + GetOpen5eDatabasePath()))
        {
            await con.OpenAsync(cancellationToken);

            using (SqliteCommand cmd = con.CreateCommand())
            {
                cmd.CommandText =
                @"SELECT raw_json
                  FROM open5e_entries
                  WHERE resource_type = 'spells'
                  ORDER BY name;";

                using (SqliteDataReader reader = await cmd.ExecuteReaderAsync(cancellationToken))
                {
                    while (await reader.ReadAsync(cancellationToken))
                    {
                        string rawJson = reader.IsDBNull(0) ? "" : reader.GetString(0);
                        if (string.IsNullOrWhiteSpace(rawJson))
                            continue;

                        SpellInfo spell = ParseSpell(rawJson);
                        if (spell != null)
                            loaded.Add(spell);
                    }
                }
            }
        }

        lock (_sync)
        {
            _spells = loaded;
        }

        _logger.LogInformation("Spell index loaded. Count: {Count}", loaded.Count);
    }

    public SpellIndexStatus GetStatus()
    {
        List<SpellInfo> spells = GetSnapshot();

        SpellIndexStatus status = new SpellIndexStatus();
        status.SpellCount = spells.Count;
        status.Classes = spells.SelectMany(x => x.Classes).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().OrderBy(x => x).ToList();
        status.Schools = spells.Select(x => x.School).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().OrderBy(x => x).ToList();
        status.TargetTypes = spells.Select(x => x.TargetType).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().OrderBy(x => x).ToList();
        return status;
    }

    public List<SpellListItem> Search(SpellFilter filter)
    {
        IEnumerable<SpellInfo> query = GetSnapshot();

        if (filter != null)
        {
            if (!string.IsNullOrWhiteSpace(filter.ClassName))
                query = query.Where(x => x.Classes.Any(c => string.Equals(c, filter.ClassName, StringComparison.OrdinalIgnoreCase)));

            if (filter.Level.HasValue)
                query = query.Where(x => x.Level == filter.Level.Value);

            if (!string.IsNullOrWhiteSpace(filter.School))
                query = query.Where(x => string.Equals(x.School, filter.School, StringComparison.OrdinalIgnoreCase));

            if (!string.IsNullOrWhiteSpace(filter.TargetType))
                query = query.Where(x => string.Equals(x.TargetType, filter.TargetType, StringComparison.OrdinalIgnoreCase));
        }

        return query
            .OrderBy(x => x.Level)
            .ThenBy(x => x.Name)
            .Select(x => new SpellListItem
            {
                Name = x.Name,
                Slug = x.Slug,
                Level = x.Level,
                School = x.School,
                CastingTime = x.CastingTime,
                RangeText = x.RangeText,
                Duration = x.Duration,
                Ritual = x.Ritual,
                Concentration = x.Concentration
            })
            .ToList();
    }

    public SpellInfo GetBySlug(string slug)
    {
        if (string.IsNullOrWhiteSpace(slug))
            return null;

        return GetSnapshot().FirstOrDefault(x => string.Equals(x.Slug, slug, StringComparison.OrdinalIgnoreCase));
    }

    private List<SpellInfo> GetSnapshot()
    {
        lock (_sync)
        {
            return new List<SpellInfo>(_spells);
        }
    }

    private string GetOpen5eDatabasePath()
    {
        if (Path.IsPathRooted(_open5eOptions.DatabasePath))
            return _open5eOptions.DatabasePath;

        return Path.Combine(AppContext.BaseDirectory, _open5eOptions.DatabasePath);
    }

    private SpellInfo ParseSpell(string rawJson)
    {
        using (JsonDocument document = JsonDocument.Parse(rawJson))
        {
            JsonElement root = document.RootElement;
            SpellInfo spell = new SpellInfo();

            spell.RawJson = rawJson;
            spell.Name = ReadString(root, "name");
            spell.Slug = ReadString(root, "slug");
            if (string.IsNullOrWhiteSpace(spell.Slug))
                spell.Slug = MakeSlug(spell.Name);

            spell.Level = ReadInt(root, "level") ?? 0;

            JsonElement school;
            if (root.TryGetProperty("school", out school) && school.ValueKind == JsonValueKind.Object)
                spell.School = ReadString(school, "name");

            spell.CastingTime = ReadString(root, "casting_time");
            spell.RangeText = ReadString(root, "range_text");
            spell.Duration = ReadString(root, "duration");
            spell.Ritual = ReadBool(root, "ritual");
            spell.Concentration = ReadBool(root, "concentration");

            spell.Verbal = ReadBool(root, "verbal");
            spell.Somatic = ReadBool(root, "somatic");
            spell.Material = ReadBool(root, "material");
            spell.MaterialConsumed = ReadBool(root, "material_consumed");
            spell.MaterialSpecified = ReadString(root, "material_specified");

            spell.TargetType = ReadString(root, "target_type");
            spell.TargetCount = ReadInt(root, "target_count");
            spell.AttackRoll = ReadBool(root, "attack_roll");
            spell.SavingThrowAbility = ReadString(root, "saving_throw_ability");
            spell.DamageRoll = ReadString(root, "damage_roll");

            JsonElement damageTypes;
            if (root.TryGetProperty("damage_types", out damageTypes) && damageTypes.ValueKind == JsonValueKind.Array)
            {
                foreach (JsonElement item in damageTypes.EnumerateArray())
                    spell.DamageTypes.Add(item.ToString());
            }

            JsonElement classes;
            if (root.TryGetProperty("classes", out classes) && classes.ValueKind == JsonValueKind.Array)
            {
                foreach (JsonElement item in classes.EnumerateArray())
                {
                    if (item.ValueKind == JsonValueKind.Object)
                    {
                        string name = ReadString(item, "name");
                        if (!string.IsNullOrWhiteSpace(name))
                            spell.Classes.Add(name);
                    }
                    else
                    {
                        string text = item.ToString();
                        if (!string.IsNullOrWhiteSpace(text))
                            spell.Classes.Add(text);
                    }
                }
            }

            spell.Description = ReadString(root, "desc");
            spell.HigherLevel = ReadString(root, "higher_level");

            return spell;
        }
    }

    private static string ReadString(JsonElement element, string propertyName)
    {
        JsonElement property;
        if (!element.TryGetProperty(propertyName, out property))
            return "";

        if (property.ValueKind == JsonValueKind.String)
            return property.GetString() ?? "";

        if (property.ValueKind == JsonValueKind.Number || property.ValueKind == JsonValueKind.True || property.ValueKind == JsonValueKind.False)
            return property.ToString();

        return "";
    }

    private static int? ReadInt(JsonElement element, string propertyName)
    {
        JsonElement property;
        if (!element.TryGetProperty(propertyName, out property))
            return null;

        int value;
        if (property.ValueKind == JsonValueKind.Number && property.TryGetInt32(out value))
            return value;

        return null;
    }

    private static bool ReadBool(JsonElement element, string propertyName)
    {
        JsonElement property;
        if (!element.TryGetProperty(propertyName, out property))
            return false;

        return property.ValueKind == JsonValueKind.True;
    }

    private static string MakeSlug(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return "unknown-spell";

        string slug = name.Trim().ToLowerInvariant();
        slug = slug.Replace(" ", "-");
        slug = slug.Replace("'", "");
        slug = slug.Replace(",", "");
        slug = slug.Replace(".", "");
        return slug;
    }
}
