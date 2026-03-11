using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Options;

public sealed class Open5eConditionIconSyncService
{
    private readonly HttpClient _httpClient;
    private readonly Open5eOptions _open5eOptions;
    private readonly Open5eIconOptions _iconOptions;
    private readonly ILogger<Open5eConditionIconSyncService> _logger;
    private readonly SemaphoreSlim _syncLock;

    public Open5eConditionIconSyncService(
        HttpClient httpClient,
        IOptions<Open5eOptions> open5eOptions,
        IOptions<Open5eIconOptions> iconOptions,
        ILogger<Open5eConditionIconSyncService> logger)
    {
        _httpClient = httpClient;
        _open5eOptions = open5eOptions.Value;
        _iconOptions = iconOptions.Value;
        _logger = logger;
        _syncLock = new SemaphoreSlim(1, 1);
    }

    public async Task SyncAsync(CancellationToken cancellationToken)
    {
        await _syncLock.WaitAsync(cancellationToken);
        try
        {
            string databasePath = GetAbsoluteDatabasePath();
            if (!File.Exists(databasePath))
            {
                _logger.LogInformation("Condition icon sync skipped. Database not found: {Path}", databasePath);
                return;
            }

            string localRoot = GetAbsoluteLocalRoot();
            Directory.CreateDirectory(localRoot);

            if (!_iconOptions.ForceRefresh && IconsAlreadyPresent(localRoot))
            {
                _logger.LogInformation("Condition icon sync skipped. Icons already present.");
                return;
            }

            using (SqliteConnection connection = new SqliteConnection("Data Source=" + databasePath))
            {
                await connection.OpenAsync(cancellationToken);

                List<ConditionIconRow> rows = await LoadConditionRowsAsync(connection, cancellationToken);
                if (rows.Count == 0)
                {
                    _logger.LogInformation("No condition rows found for icon sync.");
                    return;
                }

                int updatedCount = 0;

                for (int i = 0; i < rows.Count; i++)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    ConditionIconUpdate update = BuildUpdate(rows[i].RawJson);
                    if (update == null || string.IsNullOrWhiteSpace(update.RemoteUrl) || string.IsNullOrWhiteSpace(update.LocalFileName))
                        continue;

                    string localFilePath = Path.Combine(localRoot, update.LocalFileName);
                    if (_iconOptions.ForceRefresh || !File.Exists(localFilePath))
                    {
                        await DownloadFileAsync(update.RemoteUrl, localFilePath, cancellationToken);
                    }

                    string newRawJson = RewriteIconFileUrl(rows[i].RawJson, _iconOptions.PublicBasePath + update.LocalFileName);
                    if (!string.Equals(newRawJson, rows[i].RawJson, StringComparison.Ordinal))
                    {
                        await UpdateRawJsonAsync(connection, rows[i].ApiUrl, newRawJson, cancellationToken);
                        updatedCount++;
                    }
                }

                _logger.LogInformation("Condition icon sync completed. Updated {Count} rows.", updatedCount);
            }
        }
        finally
        {
            _syncLock.Release();
        }
    }

    private async Task<List<ConditionIconRow>> LoadConditionRowsAsync(SqliteConnection connection, CancellationToken cancellationToken)
    {
        List<ConditionIconRow> rows = new List<ConditionIconRow>();

        using (SqliteCommand command = connection.CreateCommand())
        {
            command.CommandText = @"
SELECT api_url, raw_json
FROM open5e_entries
WHERE resource_type = 'conditions'
ORDER BY name;";

            using (SqliteDataReader reader = await command.ExecuteReaderAsync(cancellationToken))
            {
                while (await reader.ReadAsync(cancellationToken))
                {
                    ConditionIconRow row = new ConditionIconRow();
                    row.ApiUrl = reader.IsDBNull(0) ? "" : reader.GetString(0);
                    row.RawJson = reader.IsDBNull(1) ? "" : reader.GetString(1);
                    rows.Add(row);
                }
            }
        }

        return rows;
    }

    private async Task UpdateRawJsonAsync(SqliteConnection connection, string apiUrl, string rawJson, CancellationToken cancellationToken)
    {
        using (SqliteCommand command = connection.CreateCommand())
        {
            command.CommandText = @"
UPDATE open5e_entries
SET raw_json = $raw_json
WHERE api_url = $api_url;";
            command.Parameters.AddWithValue("$raw_json", rawJson);
            command.Parameters.AddWithValue("$api_url", apiUrl);
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
    }

    private ConditionIconUpdate BuildUpdate(string rawJson)
    {
        if (string.IsNullOrWhiteSpace(rawJson))
            return null;

        using (JsonDocument document = JsonDocument.Parse(rawJson))
        {
            JsonElement root = document.RootElement;
            JsonElement icon;
            if (!root.TryGetProperty("icon", out icon) || icon.ValueKind != JsonValueKind.Object)
                return null;

            string fileUrl = ReadString(icon, "file_url");
            string key = ReadString(icon, "key");
            string name = ReadString(root, "name");

            if (string.IsNullOrWhiteSpace(fileUrl))
                return null;

            string remoteUrl = fileUrl.StartsWith("http", StringComparison.OrdinalIgnoreCase)
                ? fileUrl
                : "https://api.open5e.com" + fileUrl;

            string extension = Path.GetExtension(fileUrl);
            if (string.IsNullOrWhiteSpace(extension))
                extension = ".svg";

            string safeName = MakeSafeFileName(!string.IsNullOrWhiteSpace(key) ? key : name);
            return new ConditionIconUpdate
            {
                RemoteUrl = remoteUrl,
                LocalFileName = safeName + extension
            };
        }
    }

    private string RewriteIconFileUrl(string rawJson, string newFileUrl)
    {
        using (JsonDocument document = JsonDocument.Parse(rawJson))
        {
            JsonElement root = document.RootElement;
            using (MemoryStream ms = new MemoryStream())
            {
                using (Utf8JsonWriter writer = new Utf8JsonWriter(ms, new JsonWriterOptions { Indented = false }))
                {
                    writer.WriteStartObject();

                    foreach (JsonProperty prop in root.EnumerateObject())
                    {
                        if (prop.NameEquals("icon") && prop.Value.ValueKind == JsonValueKind.Object)
                        {
                            writer.WritePropertyName("icon");
                            writer.WriteStartObject();

                            foreach (JsonProperty iconProp in prop.Value.EnumerateObject())
                            {
                                if (iconProp.NameEquals("file_url"))
                                {
                                    writer.WriteString("file_url", newFileUrl);
                                }
                                else
                                {
                                    iconProp.WriteTo(writer);
                                }
                            }

                            writer.WriteEndObject();
                        }
                        else
                        {
                            prop.WriteTo(writer);
                        }
                    }

                    writer.WriteEndObject();
                }

                return System.Text.Encoding.UTF8.GetString(ms.ToArray());
            }
        }
    }

    private async Task DownloadFileAsync(string url, string localFilePath, CancellationToken cancellationToken)
    {
        using (HttpResponseMessage response = await _httpClient.GetAsync(url, cancellationToken))
        {
            response.EnsureSuccessStatusCode();

            using (Stream input = await response.Content.ReadAsStreamAsync(cancellationToken))
            using (FileStream output = new FileStream(localFilePath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                await input.CopyToAsync(output, cancellationToken);
            }
        }
    }

    private bool IconsAlreadyPresent(string localRoot)
    {
        if (!Directory.Exists(localRoot))
            return false;

        string[] files = Directory.GetFiles(localRoot, "*.*", SearchOption.TopDirectoryOnly);
        return files.Length > 0;
    }

    private string GetAbsoluteDatabasePath()
    {
        if (Path.IsPathRooted(_open5eOptions.DatabasePath))
            return _open5eOptions.DatabasePath;

        return Path.Combine(AppContext.BaseDirectory, _open5eOptions.DatabasePath);
    }

    private string GetAbsoluteLocalRoot()
    {
        if (Path.IsPathRooted(_iconOptions.LocalRoot))
            return _iconOptions.LocalRoot;

        return Path.Combine(AppContext.BaseDirectory, _iconOptions.LocalRoot);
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

    private static string MakeSafeFileName(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return "condition_icon";

        char[] invalid = Path.GetInvalidFileNameChars();
        string result = value.Trim().ToLowerInvariant();

        for (int i = 0; i < invalid.Length; i++)
            result = result.Replace(invalid[i], '_');

        result = result.Replace(' ', '_');
        result = result.Replace('/', '_');
        result = result.Replace('\\', '_');
        return result;
    }

    private sealed class ConditionIconRow
    {
        public string ApiUrl { get; set; }
        public string RawJson { get; set; }
    }

    private sealed class ConditionIconUpdate
    {
        public string RemoteUrl { get; set; }
        public string LocalFileName { get; set; }
    }
}
