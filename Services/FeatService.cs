using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Options;

public sealed class FeatService
{
    private readonly Open5eOptions _open5eOptions;
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<FeatService> _logger;
    private readonly object _sync = new object();
    private List<FeatInfo> _feats;

    public FeatService(
        IOptions<Open5eOptions> open5eOptions,
        IWebHostEnvironment environment,
        ILogger<FeatService> logger)
    {
        _open5eOptions = open5eOptions.Value;
        _environment = environment;
        _logger = logger;
        _feats = new List<FeatInfo>();
    }

    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        List<FeatInfo> loaded = new List<FeatInfo>();

        using (SqliteConnection con = new SqliteConnection("Data Source=" + GetOpen5eDatabasePath()))
        {
            await con.OpenAsync(cancellationToken);

            using (SqliteCommand cmd = con.CreateCommand())
            {
                cmd.CommandText =
                @"SELECT raw_json
                  FROM open5e_entries
                  WHERE resource_type = 'feats'
                  ORDER BY name;";

                using (SqliteDataReader reader = await cmd.ExecuteReaderAsync(cancellationToken))
                {
                    while (await reader.ReadAsync(cancellationToken))
                    {
                        string rawJson = reader.IsDBNull(0) ? "" : reader.GetString(0);
                        if (string.IsNullOrWhiteSpace(rawJson))
                            continue;

                        FeatInfo feat = ParseFeat(rawJson);
                        if (feat != null)
                            loaded.Add(feat);
                    }
                }
            }
        }

        lock (_sync)
        {
            _feats = loaded;
        }

        _logger.LogInformation("Feat index loaded. Count: {Count}", loaded.Count);
    }

    public FeatIndexStatus GetStatus()
    {
        List<FeatInfo> feats = GetSnapshot();
        FeatIndexStatus status = new FeatIndexStatus();
        status.FeatCount = feats.Count;
        status.Types = feats.Select(x => x.Type).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().OrderBy(x => x).ToList();
        return status;
    }

    public List<FeatListItem> Search(FeatFilter filter)
    {
        IEnumerable<FeatInfo> query = GetSnapshot();

        if (filter != null)
        {
            if (!string.IsNullOrWhiteSpace(filter.Type))
                query = query.Where(x => string.Equals(x.Type, filter.Type, StringComparison.OrdinalIgnoreCase));

            if (filter.HasPrerequisite.HasValue)
                query = query.Where(x => x.HasPrerequisite == filter.HasPrerequisite.Value);

            if (filter.RequiredLevelAtLeast.HasValue)
                query = query.Where(x => x.RequiredLevel.HasValue && x.RequiredLevel.Value >= filter.RequiredLevelAtLeast.Value);

            if (!string.IsNullOrWhiteSpace(filter.NameContains))
                query = query.Where(x => !string.IsNullOrWhiteSpace(x.Name) && x.Name.IndexOf(filter.NameContains, StringComparison.OrdinalIgnoreCase) >= 0);
        }

        return query
            .OrderBy(x => x.Name)
            .Select(x => new FeatListItem
            {
                Name = x.Name,
                Slug = x.Slug,
                Type = x.Type,
                HasPrerequisite = x.HasPrerequisite,
                PrerequisiteText = x.PrerequisiteText,
                RequiredLevel = x.RequiredLevel
            })
            .ToList();
    }

    public FeatInfo GetBySlug(string slug)
    {
        if (string.IsNullOrWhiteSpace(slug))
            return null;

        return GetSnapshot().FirstOrDefault(x => string.Equals(x.Slug, slug, StringComparison.OrdinalIgnoreCase));
    }

    private List<FeatInfo> GetSnapshot()
    {
        lock (_sync)
        {
            return new List<FeatInfo>(_feats);
        }
    }

    private string GetOpen5eDatabasePath()
    {
        if (Path.IsPathRooted(_open5eOptions.DatabasePath))
            return _open5eOptions.DatabasePath;

        return Path.Combine(AppContext.BaseDirectory, _open5eOptions.DatabasePath);
    }

    private FeatInfo ParseFeat(string rawJson)
    {
        using (JsonDocument document = JsonDocument.Parse(rawJson))
        {
            JsonElement root = document.RootElement;
            FeatInfo feat = new FeatInfo();

            feat.RawJson = rawJson;
            feat.Name = ReadString(root, "name");
            feat.Slug = ReadString(root, "key");
            if (string.IsNullOrWhiteSpace(feat.Slug))
                feat.Slug = MakeSlug(feat.Name);

            feat.Type = ReadString(root, "type");
            feat.HasPrerequisite = ReadBool(root, "has_prerequisite");
            feat.PrerequisiteText = ReadString(root, "prerequisite");
            feat.Description = ReadString(root, "desc");

            JsonElement benefits;
            if (root.TryGetProperty("benefits", out benefits) && benefits.ValueKind == JsonValueKind.Array)
            {
                foreach (JsonElement item in benefits.EnumerateArray())
                {
                    if (item.ValueKind == JsonValueKind.Object)
                    {
                        string desc = ReadString(item, "desc");
                        if (!string.IsNullOrWhiteSpace(desc))
                            feat.Benefits.Add(desc);
                    }
                    else
                    {
                        string text = item.ToString();
                        if (!string.IsNullOrWhiteSpace(text))
                            feat.Benefits.Add(text);
                    }
                }
            }

            ParsePrerequisites(feat);
            return feat;
        }
    }

    private void ParsePrerequisites(FeatInfo feat)
    {
        string text = feat.PrerequisiteText ?? "";
        if (string.IsNullOrWhiteSpace(text))
            return;

        Match levelMatch = Regex.Match(text, @"level\s*(\d+)\+?", RegexOptions.IgnoreCase);
        if (levelMatch.Success)
        {
            int level;
            if (int.TryParse(levelMatch.Groups[1].Value, out level))
                feat.RequiredLevel = level;
        }

        ParseAbilityRequirement(feat, text, "strength");
        ParseAbilityRequirement(feat, text, "dexterity");
        ParseAbilityRequirement(feat, text, "constitution");
        ParseAbilityRequirement(feat, text, "intelligence");
        ParseAbilityRequirement(feat, text, "wisdom");
        ParseAbilityRequirement(feat, text, "charisma");

        if (text.IndexOf("proficiency", StringComparison.OrdinalIgnoreCase) >= 0)
            feat.RequiredProficiencyText = text;

        if (text.IndexOf("feature", StringComparison.OrdinalIgnoreCase) >= 0 ||
            text.IndexOf("ki", StringComparison.OrdinalIgnoreCase) >= 0)
            feat.RequiredFeatureText = text;
    }

    private void ParseAbilityRequirement(FeatInfo feat, string text, string ability)
    {
        Match match = Regex.Match(text, ability + @"\s*(\d+)", RegexOptions.IgnoreCase);
        if (match.Success)
        {
            int score;
            if (int.TryParse(match.Groups[1].Value, out score))
            {
                FeatAbilityRequirement req = new FeatAbilityRequirement();
                req.Ability = FirstUpper(ability);
                req.Score = score;
                feat.RequiredAbilityScores.Add(req);
            }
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
            return "unknown-feat";

        string slug = name.Trim().ToLowerInvariant();
        slug = slug.Replace(" ", "-");
        slug = slug.Replace("'", "");
        slug = slug.Replace(",", "");
        slug = slug.Replace(".", "");
        return slug;
    }

    private static string FirstUpper(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return text;
        if (text.Length == 1)
            return text.ToUpperInvariant();
        return char.ToUpperInvariant(text[0]) + text.Substring(1).ToLowerInvariant();
    }
}
