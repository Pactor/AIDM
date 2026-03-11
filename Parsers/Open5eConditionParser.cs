using System;
using System.Collections.Generic;
using System.Text.Json;

public static class Open5eConditionParser
{
    public static Open5eCondition ParseFromRawJson(string rawJson)
    {
        if (string.IsNullOrWhiteSpace(rawJson))
            throw new ArgumentNullException("rawJson");

        JsonDocument document = JsonDocument.Parse(rawJson);
        try
        {
            JsonElement root = document.RootElement;
            Open5eCondition model = new Open5eCondition();

            model.Url = ReadString(root, "url");
            model.Key = ReadString(root, "key");
            model.Name = ReadString(root, "name");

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
                    model.PublisherName = ReadString(publisher, "name");

                JsonElement gamesystem;
                if (doc.TryGetProperty("gamesystem", out gamesystem) && gamesystem.ValueKind == JsonValueKind.Object)
                    model.GameSystemName = ReadString(gamesystem, "name");
            }

            JsonElement icon;
            if (root.TryGetProperty("icon", out icon) && icon.ValueKind == JsonValueKind.Object)
            {
                model.IconName = ReadString(icon, "name");
                model.IconKey = ReadString(icon, "key");
                model.IconUrl = ReadString(icon, "url");
                model.IconFileUrl = ReadString(icon, "file_url");
                model.IconAltText = ReadString(icon, "alt_text");
                model.IconAttribution = ReadString(icon, "attribution");
            }

            JsonElement descriptions;
            if (root.TryGetProperty("descriptions", out descriptions) && descriptions.ValueKind == JsonValueKind.Array)
            {
                foreach (JsonElement item in descriptions.EnumerateArray())
                {
                    Open5eConditionDescription desc = new Open5eConditionDescription();
                    desc.Description = ReadString(item, "desc");
                    desc.Document = ReadString(item, "document");
                    desc.GameSystem = ReadString(item, "gamesystem");
                    model.Descriptions.Add(desc);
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

    public static Open5eConditionDisplayModel ToDisplayModel(Open5eCondition source)
    {
        Open5eConditionDisplayModel model = new Open5eConditionDisplayModel();
        model.Title = source.Name;
        model.Subtitle = source.DocumentDisplayName;

        model.SummaryItems.Add(new Open5eDisplayItem("Key", source.Key));
        model.SummaryItems.Add(new Open5eDisplayItem("Source", source.DocumentDisplayName));
        model.SummaryItems.Add(new Open5eDisplayItem("Publisher", source.PublisherName));
        model.SummaryItems.Add(new Open5eDisplayItem("Game System", source.GameSystemName));
        model.SummaryItems.Add(new Open5eDisplayItem("Permalink", source.DocumentPermalink));

        model.IconItems.Add(new Open5eDisplayItem("Icon Name", source.IconName));
        model.IconItems.Add(new Open5eDisplayItem("Icon Key", source.IconKey));
        model.IconItems.Add(new Open5eDisplayItem("Icon Url", source.IconUrl));
        model.IconItems.Add(new Open5eDisplayItem("Icon File Url", source.IconFileUrl));
        model.IconItems.Add(new Open5eDisplayItem("Icon Alt Text", source.IconAltText));
        model.IconItems.Add(new Open5eDisplayItem("Icon Attribution", source.IconAttribution));

        model.Descriptions = source.Descriptions;
        return model;
    }

    private static string BuildExtraJson(JsonElement root)
    {
        string[] handled =
        {
            "url","key","document","icon","descriptions","name"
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
