using System;
using System.Collections.Generic;
using System.Text.Json;

public static class Open5eFeatParser
{
    public static Open5eFeat ParseFromRawJson(string rawJson)
    {
        if (string.IsNullOrWhiteSpace(rawJson))
            throw new ArgumentNullException("rawJson");

        JsonDocument document = JsonDocument.Parse(rawJson);
        try
        {
            JsonElement root = document.RootElement;
            Open5eFeat model = new Open5eFeat();

            model.Url = ReadString(root, "url");
            model.Key = ReadString(root, "key");
            model.Name = ReadString(root, "name");
            model.Description = ReadString(root, "desc");
            model.Prerequisite = ReadString(root, "prerequisite");
            model.Type = ReadString(root, "type");

            bool hasPre;
            if (root.TryGetProperty("has_prerequisite", out JsonElement hp) && hp.ValueKind == JsonValueKind.True)
                hasPre = true;
            else
                hasPre = false;
            model.HasPrerequisite = hasPre;

            JsonElement benefits;
            if (root.TryGetProperty("benefits", out benefits) && benefits.ValueKind == JsonValueKind.Array)
            {
                foreach (JsonElement item in benefits.EnumerateArray())
                {
                    model.Benefits.Add(ReadString(item, "desc"));
                }
            }

            JsonElement doc;
            if (root.TryGetProperty("document", out doc))
            {
                model.DocumentName = ReadString(doc, "name");
                model.DocumentDisplayName = ReadString(doc, "display_name");
                model.DocumentKey = ReadString(doc, "key");
                model.DocumentPermalink = ReadString(doc, "permalink");

                JsonElement publisher;
                if (doc.TryGetProperty("publisher", out publisher))
                    model.PublisherName = ReadString(publisher, "name");

                JsonElement gamesystem;
                if (doc.TryGetProperty("gamesystem", out gamesystem))
                    model.GameSystemName = ReadString(gamesystem, "name");
            }

            model.ExtraJson = "{}";
            return model;
        }
        finally
        {
            document.Dispose();
        }
    }

    public static Open5eFeatDisplayModel ToDisplayModel(Open5eFeat source)
    {
        Open5eFeatDisplayModel model = new Open5eFeatDisplayModel();

        model.Title = source.Name;
        model.Subtitle = source.Type;

        model.SummaryItems.Add(new Open5eDisplayItem("Type", source.Type));
        model.SummaryItems.Add(new Open5eDisplayItem("Prerequisite", source.Prerequisite));
        model.SummaryItems.Add(new Open5eDisplayItem("Has Prerequisite", source.HasPrerequisite.ToString()));
        model.SummaryItems.Add(new Open5eDisplayItem("Source", source.DocumentDisplayName));
        model.SummaryItems.Add(new Open5eDisplayItem("Publisher", source.PublisherName));
        model.SummaryItems.Add(new Open5eDisplayItem("Game System", source.GameSystemName));
        model.SummaryItems.Add(new Open5eDisplayItem("Description", source.Description));

        model.Benefits = source.Benefits;

        return model;
    }

    private static string ReadString(JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out JsonElement prop))
            return "";

        if (prop.ValueKind == JsonValueKind.String)
            return prop.GetString() ?? "";

        return prop.ToString();
    }
}
