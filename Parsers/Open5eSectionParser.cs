using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;

public static class Open5eSectionParser
{
    public static Open5eSection ParseFromRawJson(string rawJson)
    {
        if (string.IsNullOrWhiteSpace(rawJson))
            throw new ArgumentNullException("rawJson");

        JsonDocument document = JsonDocument.Parse(rawJson);
        try
        {
            JsonElement root = document.RootElement;
            Open5eSection model = new Open5eSection();

            model.Slug = ReadString(root, "slug");
            model.Name = ReadString(root, "name");
            model.Description = ReadString(root, "desc");
            model.Parent = ReadString(root, "parent");
            model.DocumentSlug = ReadString(root, "document__slug");
            model.DocumentTitle = ReadString(root, "document__title");
            model.DocumentLicenseUrl = ReadString(root, "document__license_url");
            model.DocumentUrl = ReadString(root, "document__url");

            model.Blocks = ParseMarkdown(model.Description);
            model.ExtraJson = BuildExtraJson(root);

            return model;
        }
        finally
        {
            document.Dispose();
        }
    }

    public static Open5eSectionDisplayModel ToDisplayModel(Open5eSection source)
    {
        Open5eSectionDisplayModel model = new Open5eSectionDisplayModel();
        model.Title = source.Name;
        model.Subtitle = source.Parent;

        model.SummaryItems.Add(new Open5eDisplayItem("Parent", source.Parent));
        model.SummaryItems.Add(new Open5eDisplayItem("Document", source.DocumentTitle));
        model.SummaryItems.Add(new Open5eDisplayItem("Document Slug", source.DocumentSlug));
        model.SummaryItems.Add(new Open5eDisplayItem("Document Url", source.DocumentUrl));
        model.SummaryItems.Add(new Open5eDisplayItem("License Url", source.DocumentLicenseUrl));

        model.Blocks = source.Blocks;
        return model;
    }

    private static List<Open5eSectionContentBlock> ParseMarkdown(string markdown)
    {
        List<Open5eSectionContentBlock> blocks = new List<Open5eSectionContentBlock>();
        if (string.IsNullOrWhiteSpace(markdown))
            return blocks;

        string normalized = markdown.Replace("\r\n", "\n").Replace("\r", "\n");
        string[] lines = normalized.Split('\n');

        Open5eSectionContentBlock current = new Open5eSectionContentBlock();
        current.Heading = "Overview";
        StringBuilder body = new StringBuilder();

        int i = 0;
        while (i < lines.Length)
        {
            string line = (lines[i] ?? "").Trim();

            if (string.IsNullOrWhiteSpace(line))
            {
                if (body.Length > 0)
                    body.AppendLine();
                i++;
                continue;
            }

            if (IsTableHeaderLine(line) && i + 1 < lines.Length && IsTableDivider(lines[i + 1]))
            {
                FinalizeBlock(current, body, blocks);

                Open5eSectionTable table = new Open5eSectionTable();
                table.Title = current.Heading;
                table.Headers.AddRange(SplitMarkdownRow(line));
                i += 2;

                while (i < lines.Length)
                {
                    string rowLine = (lines[i] ?? "").Trim();
                    if (string.IsNullOrWhiteSpace(rowLine) || !rowLine.StartsWith("|"))
                        break;

                    Open5eSectionTableRow row = new Open5eSectionTableRow();
                    row.Cells.AddRange(SplitMarkdownRow(rowLine));
                    table.Rows.Add(row);
                    i++;
                }

                Open5eSectionContentBlock tableBlock = new Open5eSectionContentBlock();
                tableBlock.Heading = string.IsNullOrWhiteSpace(current.Heading) ? "Table" : current.Heading;
                tableBlock.Tables.Add(table);
                blocks.Add(tableBlock);

                current = new Open5eSectionContentBlock();
                current.Heading = "Overview";
                body = new StringBuilder();
                continue;
            }

            if (IsHeading(line))
            {
                FinalizeBlock(current, body, blocks);
                current = new Open5eSectionContentBlock();
                current.Heading = CleanHeading(line);
                body = new StringBuilder();
                i++;
                continue;
            }

            if (IsBullet(line))
            {
                current.BulletPoints.Add(CleanBullet(line));
                i++;
                continue;
            }

            body.AppendLine(line);
            i++;
        }

        FinalizeBlock(current, body, blocks);
        return blocks;
    }

    private static bool IsHeading(string line)
    {
        return line.StartsWith("#") || line.StartsWith("##") || line.StartsWith("###") || line.StartsWith("####") || line.StartsWith("**");
    }

    private static bool IsBullet(string line)
    {
        return line.StartsWith("- ") || line.StartsWith("* ");
    }

    private static string CleanBullet(string line)
    {
        string text = line.Trim();
        if (text.StartsWith("- ") || text.StartsWith("* "))
            return text.Substring(2).Trim();
        return text;
    }

    private static bool IsTableHeaderLine(string line)
    {
        return line.StartsWith("|") && line.EndsWith("|");
    }

    private static bool IsTableDivider(string line)
    {
        string t = (line ?? "").Trim();
        return t.StartsWith("|") && t.IndexOf("---", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private static List<string> SplitMarkdownRow(string line)
    {
        List<string> list = new List<string>();
        string trimmed = line.Trim();

        if (trimmed.StartsWith("|"))
            trimmed = trimmed.Substring(1);
        if (trimmed.EndsWith("|"))
            trimmed = trimmed.Substring(0, trimmed.Length - 1);

        string[] parts = trimmed.Split('|');
        for (int i = 0; i < parts.Length; i++)
            list.Add(parts[i].Trim());

        return list;
    }

    private static void FinalizeBlock(Open5eSectionContentBlock current, StringBuilder body, List<Open5eSectionContentBlock> blocks)
    {
        current.Body = body.ToString().Trim();
        if (string.IsNullOrWhiteSpace(current.Heading) &&
            string.IsNullOrWhiteSpace(current.Body) &&
            current.BulletPoints.Count == 0 &&
            current.Tables.Count == 0)
            return;

        blocks.Add(current);
    }

    private static string CleanHeading(string line)
    {
        string text = line.Trim();
        while (text.StartsWith("#"))
            text = text.Substring(1).Trim();

        text = text.Replace("**_", "").Replace("_**", "");
        text = text.Replace("**", "").Replace("__", "");
        return text.Trim();
    }

    private static string BuildExtraJson(JsonElement root)
    {
        string[] handled =
        {
            "slug","name","desc","document__slug","document__title","document__license_url","document__url","parent"
        };

        Dictionary<string, JsonElement> leftovers = new Dictionary<string, JsonElement>();
        foreach (JsonProperty prop in root.EnumerateObject())
        {
            if (Array.IndexOf(handled, prop.Name) < 0)
                leftovers[prop.Name] = prop.Value;
        }

        return JsonSerializer.Serialize(leftovers, new JsonSerializerOptions { WriteIndented = true });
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
}
