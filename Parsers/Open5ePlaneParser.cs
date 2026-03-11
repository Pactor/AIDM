using System;
using System.Collections.Generic;
using System.Text.Json;

public static class Open5ePlaneParser
{
    public static Open5ePlane ParseFromRawJson(string rawJson)
    {
        if (string.IsNullOrWhiteSpace(rawJson))
            throw new ArgumentNullException("rawJson");

        JsonDocument document = JsonDocument.Parse(rawJson);
        try
        {
            JsonElement root = document.RootElement;
            Open5ePlane model = new Open5ePlane();
            model.Slug = ReadString(root, "slug");
            model.Name = ReadString(root, "name");
            model.Description = ReadString(root, "desc");
            model.Parent = ReadString(root, "parent");
            model.DocumentSlug = ReadString(root, "document__slug");
            model.DocumentTitle = ReadString(root, "document__title");
            model.DocumentUrl = ReadString(root, "document__url");
            model.ExtraJson = BuildExtraJson(root);
            return model;
        }
        finally
        {
            document.Dispose();
        }
    }

    public static Open5ePlaneDisplayModel ToDisplayModel(Open5ePlane source)
    {
        Open5ePlaneDisplayModel model = new Open5ePlaneDisplayModel();
        model.Title = source.Name;
        model.Subtitle = source.Parent;

        model.SummaryItems.Add(new Open5eDisplayItem("Parent", source.Parent));
        model.SummaryItems.Add(new Open5eDisplayItem("Document", source.DocumentTitle));
        model.SummaryItems.Add(new Open5eDisplayItem("Document Slug", source.DocumentSlug));
        model.SummaryItems.Add(new Open5eDisplayItem("Document Url", source.DocumentUrl));

        model.Description = source.Description;
        return model;
    }

    private static string BuildExtraJson(JsonElement root)
    {
        string[] handled =
        {
            "slug","name","desc","document__slug","document__title","document__url","parent"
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
