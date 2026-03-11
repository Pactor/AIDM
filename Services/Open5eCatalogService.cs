using System.Globalization;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Options;

public sealed class Open5eCatalogService
{
    private readonly HttpClient _httpClient;
    private readonly Open5eOptions _options;
    private readonly ILogger<Open5eCatalogService> _logger;
    private readonly JsonSerializerOptions _jsonOptions;
    private readonly SemaphoreSlim _initializeLock;

    public Open5eCatalogService(
        HttpClient httpClient,
        IOptions<Open5eOptions> options,
        ILogger<Open5eCatalogService> logger)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _logger = logger;
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };
        _initializeLock = new SemaphoreSlim(1, 1);
    }

    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        await _initializeLock.WaitAsync(cancellationToken);
        try
        {
            string databasePath = GetAbsoluteDatabasePath();
            string directory = Path.GetDirectoryName(databasePath);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            using (SqliteConnection connection = new SqliteConnection("Data Source=" + databasePath))
            {
                await connection.OpenAsync(cancellationToken);
                await EnsureSchemaAsync(connection, cancellationToken);

                if (_options.ForceRefreshOnStartup)
                {
                    await ClearImportedDataAsync(connection, cancellationToken);
                }

                int importedCount = await GetImportedCountAsync(connection, cancellationToken);
                if (importedCount > 0 && !_options.ForceRefreshOnStartup)
                {
                    _logger.LogInformation("Open5e database already populated with {Count} rows.", importedCount);
                    return;
                }

                Dictionary<string, string> manifest = await GetManifestAsync(cancellationToken);
                foreach (KeyValuePair<string, string> pair in manifest)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    if (!LooksLikeListEndpoint(pair.Value))
                    {
                        continue;
                    }

                    _logger.LogInformation("Importing {ResourceType} from {Url}", pair.Key, pair.Value);
                    await ImportEndpointAsync(connection, pair.Key, pair.Value, cancellationToken);
                }
            }
        }
        finally
        {
            _initializeLock.Release();
        }
    }

    public async Task<Open5eStatus> GetStatusAsync(CancellationToken cancellationToken)
    {
        Open5eStatus result = new Open5eStatus();

        using (SqliteConnection connection = new SqliteConnection("Data Source=" + GetAbsoluteDatabasePath()))
        {
            await connection.OpenAsync(cancellationToken);

            using (SqliteCommand command = connection.CreateCommand())
            {
                command.CommandText = "SELECT COUNT(*) FROM open5e_entries;";
                result.TotalRows = Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture);
            }

            using (SqliteCommand command = connection.CreateCommand())
            {
                command.CommandText = @"
SELECT resource_type, COUNT(*) AS row_count
FROM open5e_entries
GROUP BY resource_type
ORDER BY resource_type;";
                using (SqliteDataReader reader = await command.ExecuteReaderAsync(cancellationToken))
                {
                    while (await reader.ReadAsync(cancellationToken))
                    {
                        result.ByType.Add(new Open5eTypeCount
                        {
                            ResourceType = reader.GetString(0),
                            Count = reader.GetInt32(1)
                        });
                    }
                }
            }
        }

        return result;
    }

    public async Task<List<Open5eSearchResult>> SearchAsync(Open5eSearchRequest request, CancellationToken cancellationToken)
    {
        List<Open5eSearchResult> results = new List<Open5eSearchResult>();

        using (SqliteConnection connection = new SqliteConnection("Data Source=" + GetAbsoluteDatabasePath()))
        {
            await connection.OpenAsync(cancellationToken);

            using (SqliteCommand command = connection.CreateCommand())
            {
                string sql = @"
SELECT
    resource_type,
    name,
    slug,
    level,
    save_ability,
    document_slug,
    api_url,
    raw_json
FROM open5e_entries
WHERE 1 = 1";

                if (!string.IsNullOrWhiteSpace(request.Type))
                {
                    sql += " AND resource_type = $type";
                    command.Parameters.AddWithValue("$type", request.Type.Trim().ToLowerInvariant());
                }

                if (!string.IsNullOrWhiteSpace(request.Name))
                {
                    sql += " AND name LIKE $name";
                    command.Parameters.AddWithValue("$name", "%" + request.Name.Trim() + "%");
                }

                if (request.Level.HasValue)
                {
                    sql += " AND level = $level";
                    command.Parameters.AddWithValue("$level", request.Level.Value);
                }

                if (!string.IsNullOrWhiteSpace(request.SaveAbility))
                {
                    sql += " AND save_ability = $saveAbility";
                    command.Parameters.AddWithValue("$saveAbility", request.SaveAbility.Trim().ToLowerInvariant());
                }

                sql += " ORDER BY resource_type, level, name LIMIT $limit";
                command.Parameters.AddWithValue("$limit", request.Limit <= 0 ? 50 : request.Limit);

                command.CommandText = sql;

                using (SqliteDataReader reader = await command.ExecuteReaderAsync(cancellationToken))
                {
                    while (await reader.ReadAsync(cancellationToken))
                    {
                        Open5eSearchResult row = new Open5eSearchResult();
                        row.ResourceType = reader.IsDBNull(0) ? "" : reader.GetString(0);
                        row.Name = reader.IsDBNull(1) ? "" : reader.GetString(1);
                        row.Slug = reader.IsDBNull(2) ? "" : reader.GetString(2);
                        row.Level = reader.IsDBNull(3) ? (int?)null : reader.GetInt32(3);
                        row.SaveAbility = reader.IsDBNull(4) ? "" : reader.GetString(4);
                        row.DocumentSlug = reader.IsDBNull(5) ? "" : reader.GetString(5);
                        row.ApiUrl = reader.IsDBNull(6) ? "" : reader.GetString(6);
                        row.RawJson = reader.IsDBNull(7) ? "" : reader.GetString(7);
                        results.Add(row);
                    }
                }
            }
        }

        return results;
    }

    private async Task<Dictionary<string, string>> GetManifestAsync(CancellationToken cancellationToken)
    {
        using (HttpResponseMessage response = await _httpClient.GetAsync(_options.ApiRoot, cancellationToken))
        {
            response.EnsureSuccessStatusCode();

            string content = await response.Content.ReadAsStringAsync(cancellationToken);
            Dictionary<string, string> manifest = JsonSerializer.Deserialize<Dictionary<string, string>>(content, _jsonOptions);
            if (manifest == null || manifest.Count == 0)
            {
                throw new InvalidOperationException("Open5e root manifest returned no endpoints.");
            }

            return manifest;
        }
    }

    private async Task ImportEndpointAsync(SqliteConnection connection, string resourceType, string startUrl, CancellationToken cancellationToken)
    {
        string url = AppendQueryParameter(startUrl, "limit", _options.PageSize.ToString(CultureInfo.InvariantCulture));

        while (!string.IsNullOrWhiteSpace(url))
        {
            cancellationToken.ThrowIfCancellationRequested();

            using (HttpResponseMessage response = await _httpClient.GetAsync(url, cancellationToken))
            {
                response.EnsureSuccessStatusCode();

                string content = await response.Content.ReadAsStringAsync(cancellationToken);
                using (JsonDocument document = JsonDocument.Parse(content))
                {
                    JsonElement root = document.RootElement;

                    if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("results", out JsonElement results))
                    {
                        if (results.ValueKind == JsonValueKind.Array)
                        {
                            foreach (JsonElement item in results.EnumerateArray())
                            {
                                await UpsertEntryAsync(connection, resourceType, item, cancellationToken);
                            }
                        }

                        if (root.TryGetProperty("next", out JsonElement nextProperty) && nextProperty.ValueKind != JsonValueKind.Null)
                        {
                            url = nextProperty.GetString();
                        }
                        else
                        {
                            url = null;
                        }
                    }
                    else if (root.ValueKind == JsonValueKind.Array)
                    {
                        foreach (JsonElement item in root.EnumerateArray())
                        {
                            await UpsertEntryAsync(connection, resourceType, item, cancellationToken);
                        }

                        url = null;
                    }
                    else
                    {
                        url = null;
                    }
                }
            }
        }
    }

    private async Task UpsertEntryAsync(SqliteConnection connection, string resourceType, JsonElement item, CancellationToken cancellationToken)
    {
        string name = ReadString(item, "name");
        string slug = ReadString(item, "slug");
        string apiUrl = ReadString(item, "url");
        int? level = ReadInt(item, "level");
        string saveAbility = FirstNonEmpty(
            ReadString(item, "saving_throw"),
            ReadString(item, "save_ability"),
            ReadString(item, "save"));
        string documentSlug = ReadNestedString(item, "document", "slug");

        if (string.IsNullOrWhiteSpace(documentSlug))
        {
            documentSlug = ReadString(item, "document__slug");
        }

        if (string.IsNullOrWhiteSpace(apiUrl))
        {
            apiUrl = resourceType + "::" + FirstNonEmpty(slug, name, Guid.NewGuid().ToString("N"));
        }

        using (SqliteCommand command = connection.CreateCommand())
        {
            command.CommandText = @"
INSERT INTO open5e_entries
(
    resource_type,
    name,
    slug,
    level,
    save_ability,
    document_slug,
    api_url,
    raw_json,
    imported_utc
)
VALUES
(
    $resource_type,
    $name,
    $slug,
    $level,
    $save_ability,
    $document_slug,
    $api_url,
    $raw_json,
    $imported_utc
)
ON CONFLICT(api_url) DO UPDATE SET
    resource_type = excluded.resource_type,
    name = excluded.name,
    slug = excluded.slug,
    level = excluded.level,
    save_ability = excluded.save_ability,
    document_slug = excluded.document_slug,
    raw_json = excluded.raw_json,
    imported_utc = excluded.imported_utc;";

            command.Parameters.AddWithValue("$resource_type", resourceType.Trim().ToLowerInvariant());
            command.Parameters.AddWithValue("$name", (object)name ?? DBNull.Value);
            command.Parameters.AddWithValue("$slug", (object)slug ?? DBNull.Value);
            command.Parameters.AddWithValue("$level", (object)level ?? DBNull.Value);
            string normalizedAbility = NormalizeAbility(saveAbility);
            command.Parameters.AddWithValue("$save_ability", (object)normalizedAbility ?? DBNull.Value);
            command.Parameters.AddWithValue("$document_slug", (object)documentSlug ?? DBNull.Value);
            command.Parameters.AddWithValue("$api_url", apiUrl);
            command.Parameters.AddWithValue("$raw_json", item.GetRawText());
            command.Parameters.AddWithValue("$imported_utc", DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture));

            await command.ExecuteNonQueryAsync(cancellationToken);
        }
    }

    private async Task EnsureSchemaAsync(SqliteConnection connection, CancellationToken cancellationToken)
    {
        using (SqliteCommand command = connection.CreateCommand())
        {
            command.CommandText = @"
CREATE TABLE IF NOT EXISTS open5e_entries
(
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    resource_type TEXT NOT NULL,
    name TEXT NULL,
    slug TEXT NULL,
    level INTEGER NULL,
    save_ability TEXT NULL,
    document_slug TEXT NULL,
    api_url TEXT NOT NULL,
    raw_json TEXT NOT NULL,
    imported_utc TEXT NOT NULL,
    UNIQUE(api_url)
);

CREATE INDEX IF NOT EXISTS ix_open5e_entries_type_name
ON open5e_entries(resource_type, name);

CREATE INDEX IF NOT EXISTS ix_open5e_entries_type_level
ON open5e_entries(resource_type, level);

CREATE INDEX IF NOT EXISTS ix_open5e_entries_save_ability
ON open5e_entries(save_ability);";
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
    }

    private async Task ClearImportedDataAsync(SqliteConnection connection, CancellationToken cancellationToken)
    {
        using (SqliteCommand command = connection.CreateCommand())
        {
            command.CommandText = "DELETE FROM open5e_entries;";
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
    }

    private async Task<int> GetImportedCountAsync(SqliteConnection connection, CancellationToken cancellationToken)
    {
        using (SqliteCommand command = connection.CreateCommand())
        {
            command.CommandText = "SELECT COUNT(*) FROM open5e_entries;";
            return Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture);
        }
    }

    private string GetAbsoluteDatabasePath()
    {
        if (Path.IsPathRooted(_options.DatabasePath))
        {
            return _options.DatabasePath;
        }

        return Path.Combine(AppContext.BaseDirectory, _options.DatabasePath);
    }

    private static bool LooksLikeListEndpoint(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return false;
        }

        return url.IndexOf("/v1/", StringComparison.OrdinalIgnoreCase) >= 0
            || url.IndexOf("/v2/", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private static string AppendQueryParameter(string url, string key, string value)
    {
        if (url.IndexOf("?", StringComparison.Ordinal) >= 0)
        {
            return url + "&" + key + "=" + Uri.EscapeDataString(value);
        }

        return url + "?" + key + "=" + Uri.EscapeDataString(value);
    }

    private static string ReadString(JsonElement item, string propertyName)
    {
        if (item.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        JsonElement property;
        if (!item.TryGetProperty(propertyName, out property))
        {
            return null;
        }

        if (property.ValueKind == JsonValueKind.String)
        {
            return property.GetString();
        }

        if (property.ValueKind == JsonValueKind.Number || property.ValueKind == JsonValueKind.True || property.ValueKind == JsonValueKind.False)
        {
            return property.ToString();
        }

        return null;
    }

    private static int? ReadInt(JsonElement item, string propertyName)
    {
        if (item.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        JsonElement property;
        if (!item.TryGetProperty(propertyName, out property))
        {
            return null;
        }

        int value;
        if (property.ValueKind == JsonValueKind.Number && property.TryGetInt32(out value))
        {
            return value;
        }

        if (property.ValueKind == JsonValueKind.String)
        {
            int parsed;
            if (int.TryParse(property.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed))
            {
                return parsed;
            }
        }

        return null;
    }

    private static string ReadNestedString(JsonElement item, string outerProperty, string innerProperty)
    {
        if (item.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        JsonElement outer;
        if (!item.TryGetProperty(outerProperty, out outer))
        {
            return null;
        }

        if (outer.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        JsonElement inner;
        if (!outer.TryGetProperty(innerProperty, out inner))
        {
            return null;
        }

        if (inner.ValueKind == JsonValueKind.String)
        {
            return inner.GetString();
        }

        return null;
    }

    private static string NormalizeAbility(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        string normalized = value.Trim().ToLowerInvariant();

        if (normalized.Contains("strength"))
            return "str";
        if (normalized.Contains("dexterity"))
            return "dex";
        if (normalized.Contains("constitution"))
            return "con";
        if (normalized.Contains("intelligence"))
            return "int";
        if (normalized.Contains("wisdom"))
            return "wis";
        if (normalized.Contains("charisma"))
            return "cha";

        if (normalized == "str" || normalized == "dex" || normalized == "con" || normalized == "int" || normalized == "wis" || normalized == "cha")
            return normalized;

        return normalized;
    }

    private static string FirstNonEmpty(params string[] values)
    {
        int i;
        for (i = 0; i < values.Length; i++)
        {
            if (!string.IsNullOrWhiteSpace(values[i]))
            {
                return values[i];
            }
        }

        return "";
    }
}

public sealed class Open5eSearchRequest
{
    public string Type { get; set; } = "";
    public string Name { get; set; } = "";
    public int? Level { get; set; }
    public string SaveAbility { get; set; } = "";
    public int Limit { get; set; } = 50;
}

public sealed class Open5eSearchResult
{
    public string ResourceType { get; set; } = "";
    public string Name { get; set; } = "";
    public string Slug { get; set; } = "";
    public int? Level { get; set; }
    public string SaveAbility { get; set; } = "";
    public string DocumentSlug { get; set; } = "";
    public string ApiUrl { get; set; } = "";
    public string RawJson { get; set; } = "";
}

public sealed class Open5eStatus
{
    public int TotalRows { get; set; }
    public List<Open5eTypeCount> ByType { get; set; } = new List<Open5eTypeCount>();
}

public sealed class Open5eTypeCount
{
    public string ResourceType { get; set; } = "";
    public int Count { get; set; }
}
