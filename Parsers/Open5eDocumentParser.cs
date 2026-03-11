using System;
using System.Collections.Generic;
using System.Text.Json;

public static class Open5eDocumentParser
{
    public static Open5eDocument ParseFromRawJson(string rawJson)
    {
        if (string.IsNullOrWhiteSpace(rawJson))
            throw new ArgumentNullException("rawJson");

        JsonDocument document = JsonDocument.Parse(rawJson);
        try
        {
            JsonElement root = document.RootElement;
            Open5eDocument model = new Open5eDocument();

            model.Url = ReadString(root, "url");
            model.Key = ReadString(root, "key");
            model.DisplayName = ReadString(root, "display_name");
            model.Name = ReadString(root, "name");
            model.Description = ReadString(root, "desc");
            model.Type = ReadString(root, "type");
            model.Author = ReadString(root, "author");
            model.PublicationDate = ReadString(root, "publication_date");
            model.Permalink = ReadString(root, "permalink");
            model.DistanceUnit = ReadString(root, "distance_unit");
            model.WeightUnit = ReadString(root, "weight_unit");

            JsonElement publisher;
            if (root.TryGetProperty("publisher", out publisher) && publisher.ValueKind == JsonValueKind.Object)
            {
                model.PublisherName = ReadString(publisher, "name");
                model.PublisherKey = ReadString(publisher, "key");
                model.PublisherUrl = ReadString(publisher, "url");
            }

            JsonElement gamesystem;
            if (root.TryGetProperty("gamesystem", out gamesystem) && gamesystem.ValueKind == JsonValueKind.Object)
            {
                model.GameSystemName = ReadString(gamesystem, "name");
                model.GameSystemKey = ReadString(gamesystem, "key");
                model.GameSystemUrl = ReadString(gamesystem, "url");
            }

            JsonElement licenses;
            if (root.TryGetProperty("licenses", out licenses) && licenses.ValueKind == JsonValueKind.Array)
            {
                foreach (JsonElement item in licenses.EnumerateArray())
                {
                    Open5eLinkItem link = new Open5eLinkItem();
                    link.Name = ReadString(item, "name");
                    link.Key = ReadString(item, "key");
                    link.Url = ReadString(item, "url");
                    model.Licenses.Add(link);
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

    public static Open5eDocumentDisplayModel ToDisplayModel(Open5eDocument source)
    {
        Open5eDocumentDisplayModel model = new Open5eDocumentDisplayModel();
        model.Title = string.IsNullOrWhiteSpace(source.DisplayName) ? source.Name : source.DisplayName;
        model.Subtitle = source.Type;

        model.SummaryItems.Add(new Open5eDisplayItem("Name", source.Name));
        model.SummaryItems.Add(new Open5eDisplayItem("Key", source.Key));
        model.SummaryItems.Add(new Open5eDisplayItem("Author", source.Author));
        model.SummaryItems.Add(new Open5eDisplayItem("Publication Date", source.PublicationDate));
        model.SummaryItems.Add(new Open5eDisplayItem("Description", source.Description));
        model.SummaryItems.Add(new Open5eDisplayItem("Permalink", source.Permalink));
        model.SummaryItems.Add(new Open5eDisplayItem("Distance Unit", source.DistanceUnit));
        model.SummaryItems.Add(new Open5eDisplayItem("Weight Unit", source.WeightUnit));

        model.PublisherItems.Add(new Open5eDisplayItem("Publisher", source.PublisherName));
        model.PublisherItems.Add(new Open5eDisplayItem("Publisher Key", source.PublisherKey));
        model.PublisherItems.Add(new Open5eDisplayItem("Publisher Url", source.PublisherUrl));

        model.SystemItems.Add(new Open5eDisplayItem("Game System", source.GameSystemName));
        model.SystemItems.Add(new Open5eDisplayItem("System Key", source.GameSystemKey));
        model.SystemItems.Add(new Open5eDisplayItem("System Url", source.GameSystemUrl));

        model.Licenses = source.Licenses;
        return model;
    }

    private static string BuildExtraJson(JsonElement root)
    {
        string[] handled =
        {
            "url","key","licenses","publisher","gamesystem","display_name","name","desc",
            "type","author","publication_date","permalink","distance_unit","weight_unit"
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
