using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;

public static class Open5eBackgroundParser
{
    public static Open5eBackground ParseFromRawJson(string rawJson)
    {
        if (string.IsNullOrWhiteSpace(rawJson))
            throw new ArgumentNullException("rawJson");

        JsonDocument document = JsonDocument.Parse(rawJson);
        try
        {
            JsonElement root = document.RootElement;
            Open5eBackground model = new Open5eBackground();

            model.Url = ReadString(root, "url");
            model.Key = ReadString(root, "key");
            model.Name = ReadString(root, "name");
            model.Description = ReadString(root, "desc");

            JsonElement doc;
            if (root.TryGetProperty("document", out doc) && doc.ValueKind == JsonValueKind.Object)
            {
                model.DocumentName = ReadString(doc, "name");
                model.DocumentKey = ReadString(doc, "key");
                model.DocumentType = ReadString(doc, "type");
                model.DocumentDisplayName = ReadString(doc, "display_name");
                model.DocumentPermalink = ReadString(doc, "permalink");

                JsonElement publisher;
                if (doc.TryGetProperty("publisher", out publisher) && publisher.ValueKind == JsonValueKind.Object)
                {
                    model.PublisherName = ReadString(publisher, "name");
                    model.PublisherKey = ReadString(publisher, "key");
                    model.PublisherUrl = ReadString(publisher, "url");
                }

                JsonElement gamesystem;
                if (doc.TryGetProperty("gamesystem", out gamesystem) && gamesystem.ValueKind == JsonValueKind.Object)
                {
                    model.GameSystemName = ReadString(gamesystem, "name");
                    model.GameSystemKey = ReadString(gamesystem, "key");
                    model.GameSystemUrl = ReadString(gamesystem, "url");
                }
            }

            JsonElement benefits;
            if (root.TryGetProperty("benefits", out benefits) && benefits.ValueKind == JsonValueKind.Array)
            {
                foreach (JsonElement item in benefits.EnumerateArray())
                {
                    Open5eBackgroundBenefit benefit = new Open5eBackgroundBenefit();
                    benefit.Name = ReadString(item, "name");
                    benefit.Type = ReadString(item, "type");
                    benefit.RawDescription = ReadString(item, "desc");

                    ParseBenefitMarkdown(benefit, benefit.RawDescription);
                    model.Benefits.Add(benefit);
                }
            }

            model.ExtraJson = BuildExtraJson(root);
            return model;
        }
        finally
        {
            document.Dispose();
        }
    }

    public static Open5eBackgroundDisplayModel ToDisplayModel(Open5eBackground source)
    {
        Open5eBackgroundDisplayModel model = new Open5eBackgroundDisplayModel();
        model.Title = source.Name;
        model.Subtitle = string.IsNullOrWhiteSpace(source.DocumentDisplayName) ? source.DocumentName : source.DocumentDisplayName;

        model.SummaryItems.Add(new Open5eDisplayItem("Key", source.Key));
        model.SummaryItems.Add(new Open5eDisplayItem("Description", source.Description));
        model.SummaryItems.Add(new Open5eDisplayItem("Document", model.Subtitle));
        model.SummaryItems.Add(new Open5eDisplayItem("Publisher", source.PublisherName));
        model.SummaryItems.Add(new Open5eDisplayItem("Game System", source.GameSystemName));
        model.SummaryItems.Add(new Open5eDisplayItem("Permalink", source.DocumentPermalink));

        model.Benefits = source.Benefits;
        return model;
    }

    private static void ParseBenefitMarkdown(Open5eBackgroundBenefit benefit, string markdown)
    {
        if (string.IsNullOrWhiteSpace(markdown))
            return;

        string normalized = markdown.Replace("\r\n", "\n").Replace("\r", "\n");
        string[] lines = normalized.Split('\n');

        Open5eBackgroundSection current = new Open5eBackgroundSection();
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
                FinalizeSection(current, body, benefit.Sections);

                Open5eBackgroundTable table = new Open5eBackgroundTable();
                table.Title = GuessTableTitle(benefit.Sections);
                table.Headers.AddRange(SplitMarkdownRow(line));
                i += 2;

                while (i < lines.Length)
                {
                    string rowLine = (lines[i] ?? "").Trim();
                    if (string.IsNullOrWhiteSpace(rowLine) || !rowLine.StartsWith("|"))
                        break;

                    Open5eBackgroundTableRow row = new Open5eBackgroundTableRow();
                    row.Cells.AddRange(SplitMarkdownRow(rowLine));
                    table.Rows.Add(row);
                    i++;
                }

                benefit.Tables.Add(table);
                current = new Open5eBackgroundSection();
                current.Heading = "Overview";
                body = new StringBuilder();
                continue;
            }

            if (IsHeading(line))
            {
                FinalizeSection(current, body, benefit.Sections);
                current = new Open5eBackgroundSection();
                current.Heading = CleanHeading(line);
                body = new StringBuilder();
                i++;
                continue;
            }

            if (line.StartsWith("* "))
            {
                current.BulletPoints.Add(line.Substring(2).Trim());
                i++;
                continue;
            }

            body.AppendLine(line);
            i++;
        }

        FinalizeSection(current, body, benefit.Sections);
    }

    private static bool IsHeading(string line)
    {
        return line.StartsWith("#") || line.StartsWith("###") || line.StartsWith("####") || line.StartsWith("**");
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

    private static void FinalizeSection(Open5eBackgroundSection current, StringBuilder body, List<Open5eBackgroundSection> sections)
    {
        current.Body = body.ToString().Trim();
        if (string.IsNullOrWhiteSpace(current.Heading) && string.IsNullOrWhiteSpace(current.Body) && current.BulletPoints.Count == 0)
            return;
        sections.Add(current);
    }

    private static string GuessTableTitle(List<Open5eBackgroundSection> sections)
    {
        if (sections.Count == 0)
            return "Table";
        string heading = sections[sections.Count - 1].Heading;
        return string.IsNullOrWhiteSpace(heading) ? "Table" : heading;
    }

    private static string BuildExtraJson(JsonElement root)
    {
        string[] handled =
        {
            "url","key","benefits","document","name","desc"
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
