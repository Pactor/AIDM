using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;

public static class Open5eMagicItemParser
{
    public static Open5eMagicItem ParseFromRawJson(string rawJson)
    {
        if (string.IsNullOrWhiteSpace(rawJson))
            throw new ArgumentNullException("rawJson");

        JsonDocument document = JsonDocument.Parse(rawJson);
        try
        {
            JsonElement root = document.RootElement;
            Open5eMagicItem model = new Open5eMagicItem();

            model.Name = ReadString(root, "name");
            model.Slug = ReadString(root, "slug");
            model.ItemType = ReadString(root, "type");
            model.Description = ReadString(root, "desc");
            model.Rarity = ReadString(root, "rarity");
            model.RequiresAttunement = ReadString(root, "requires_attunement");

            model.DocumentSlug = ReadString(root, "document__slug");
            model.DocumentTitle = ReadString(root, "document__title");
            model.DocumentUrl = ReadString(root, "document__url");

            model.Sections = ParseMarkdownSections(model.Description);
            model.ExtraJson = BuildExtraJson(root);

            return model;
        }
        finally
        {
            document.Dispose();
        }
    }

    public static Open5eMagicItemDisplayModel ToDisplayModel(Open5eMagicItem source)
    {
        Open5eMagicItemDisplayModel model = new Open5eMagicItemDisplayModel();
        model.Title = source.Name;
        model.Subtitle = source.ItemType;

        model.SummaryItems.Add(new Open5eDisplayItem("Type", source.ItemType));
        model.SummaryItems.Add(new Open5eDisplayItem("Rarity", source.Rarity));
        model.SummaryItems.Add(new Open5eDisplayItem("Attunement", source.RequiresAttunement));
        model.SummaryItems.Add(new Open5eDisplayItem("Source", source.DocumentTitle));
        model.SummaryItems.Add(new Open5eDisplayItem("Source Url", source.DocumentUrl));

        model.Sections = source.Sections;
        return model;
    }

    private static List<Open5eMagicItemSection> ParseMarkdownSections(string markdown)
    {
        List<Open5eMagicItemSection> sections = new List<Open5eMagicItemSection>();
        if (string.IsNullOrWhiteSpace(markdown))
            return sections;

        string normalized = markdown.Replace("\r\n", "\n").Replace("\r", "\n");
        string[] lines = normalized.Split('\n');

        Open5eMagicItemSection current = new Open5eMagicItemSection();
        current.Heading = "Overview";
        StringBuilder body = new StringBuilder();

        for (int i = 0; i < lines.Length; i++)
        {
            string line = (lines[i] ?? "").Trim();

            if (string.IsNullOrWhiteSpace(line))
            {
                if (body.Length > 0)
                    body.AppendLine();
                continue;
            }

            if (IsHeading(line))
            {
                FinalizeSection(current, body, sections);
                current = new Open5eMagicItemSection();
                current.Heading = CleanHeading(line);
                body = new StringBuilder();
                continue;
            }

            if (line.StartsWith("* "))
            {
                current.BulletPoints.Add(line.Substring(2).Trim());
                continue;
            }

            body.AppendLine(line);
        }

        FinalizeSection(current, body, sections);
        return sections;
    }

    private static void FinalizeSection(Open5eMagicItemSection current, StringBuilder body, List<Open5eMagicItemSection> sections)
    {
        current.Body = body.ToString().Trim();
        if (string.IsNullOrWhiteSpace(current.Heading) && string.IsNullOrWhiteSpace(current.Body) && current.BulletPoints.Count == 0)
            return;
        sections.Add(current);
    }

    private static bool IsHeading(string line)
    {
        return line.StartsWith("#") || line.StartsWith("###") || line.StartsWith("**");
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
            "slug","name","type","desc","rarity","requires_attunement","document__slug","document__title","document__url"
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
