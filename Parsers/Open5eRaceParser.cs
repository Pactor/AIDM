using System;
using System.Collections.Generic;
using System.Text.Json;

public static class Open5eRaceParser
{
    public static Open5eRace ParseFromRawJson(string rawJson)
    {
        if (string.IsNullOrWhiteSpace(rawJson))
            throw new ArgumentNullException("rawJson");

        JsonDocument document = JsonDocument.Parse(rawJson);
        try
        {
            JsonElement root = document.RootElement;
            Open5eRace model = new Open5eRace();

            model.Name = ReadString(root, "name");
            model.Slug = ReadString(root, "slug");
            model.Description = ReadString(root, "desc");

            model.AbilityScoreIncreaseText = ReadString(root, "asi_desc");
            model.AbilityScoreIncreases = ParseAsiArray(root, "asi");

            model.Age = ReadString(root, "age");
            model.Alignment = ReadString(root, "alignment");
            model.Size = ReadString(root, "size");
            model.SizeRaw = ReadString(root, "size_raw");

            model.Speed = ParseObjectPairs(root, "speed");
            model.SpeedText = ReadString(root, "speed_desc");

            model.Languages = ReadString(root, "languages");
            model.Vision = ReadString(root, "vision");
            model.Traits = ReadString(root, "traits");

            model.Subraces = ParseSubraces(root);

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

    public static Open5eRaceDisplayModel ToDisplayModel(Open5eRace source)
    {
        Open5eRaceDisplayModel model = new Open5eRaceDisplayModel();
        model.Title = source.Name;
        model.Subtitle = source.DocumentTitle;

        model.SummaryItems.Add(new Open5eDisplayItem("Ability Score Increase", source.AbilityScoreIncreaseText));
        model.SummaryItems.Add(new Open5eDisplayItem("ASI Values", FormatAsi(source.AbilityScoreIncreases)));
        model.SummaryItems.Add(new Open5eDisplayItem("Age", source.Age));
        model.SummaryItems.Add(new Open5eDisplayItem("Alignment", source.Alignment));
        model.SummaryItems.Add(new Open5eDisplayItem("Size", source.Size));
        model.SummaryItems.Add(new Open5eDisplayItem("Languages", source.Languages));
        model.SummaryItems.Add(new Open5eDisplayItem("Vision", source.Vision));
        model.SummaryItems.Add(new Open5eDisplayItem("Speed", source.SpeedText));
        model.SummaryItems.Add(new Open5eDisplayItem("Source", source.DocumentTitle));
        model.SummaryItems.Add(new Open5eDisplayItem("Source Url", source.DocumentUrl));

        model.SpeedItems = source.Speed;
        model.Description = source.Description;
        model.Traits = source.Traits;
        model.Subraces = source.Subraces;

        return model;
    }

    private static List<Open5eRaceSubrace> ParseSubraces(JsonElement root)
    {
        List<Open5eRaceSubrace> list = new List<Open5eRaceSubrace>();
        JsonElement subraces;
        if (!root.TryGetProperty("subraces", out subraces) || subraces.ValueKind != JsonValueKind.Array)
            return list;

        foreach (JsonElement item in subraces.EnumerateArray())
        {
            Open5eRaceSubrace sub = new Open5eRaceSubrace();
            sub.Name = ReadString(item, "name");
            sub.Slug = ReadString(item, "slug");
            sub.Description = ReadString(item, "desc");
            sub.AbilityScoreIncreaseText = ReadString(item, "asi_desc");
            sub.AbilityScoreIncreases = ParseAsiArray(item, "asi");
            sub.Traits = ReadString(item, "traits");
            sub.DocumentSlug = ReadString(item, "document__slug");
            sub.DocumentTitle = ReadString(item, "document__title");
            sub.DocumentUrl = ReadString(item, "document__url");
            list.Add(sub);
        }

        return list;
    }

    private static List<Open5eRaceAsi> ParseAsiArray(JsonElement parent, string propertyName)
    {
        List<Open5eRaceAsi> list = new List<Open5eRaceAsi>();
        JsonElement arr;
        if (!parent.TryGetProperty(propertyName, out arr) || arr.ValueKind != JsonValueKind.Array)
            return list;

        foreach (JsonElement item in arr.EnumerateArray())
        {
            Open5eRaceAsi asi = new Open5eRaceAsi();
            JsonElement attrs;
            if (item.TryGetProperty("attributes", out attrs) && attrs.ValueKind == JsonValueKind.Array)
            {
                foreach (JsonElement a in attrs.EnumerateArray())
                    asi.Attributes.Add(a.ToString());
            }

            JsonElement value;
            if (item.TryGetProperty("value", out value) && value.ValueKind == JsonValueKind.Number)
            {
                int iv;
                if (value.TryGetInt32(out iv))
                    asi.Value = iv;
            }

            list.Add(asi);
        }

        return list;
    }

    private static List<Open5eKeyValue> ParseObjectPairs(JsonElement root, string propertyName)
    {
        List<Open5eKeyValue> list = new List<Open5eKeyValue>();
        JsonElement obj;
        if (!root.TryGetProperty(propertyName, out obj) || obj.ValueKind != JsonValueKind.Object)
            return list;

        foreach (JsonProperty prop in obj.EnumerateObject())
            list.Add(new Open5eKeyValue(prop.Name, prop.Value.ToString()));

        return list;
    }

    private static string FormatAsi(List<Open5eRaceAsi> items)
    {
        if (items == null || items.Count == 0)
            return "";

        List<string> parts = new List<string>();
        foreach (Open5eRaceAsi item in items)
        {
            string attrs = item.Attributes == null ? "" : string.Join(", ", item.Attributes.ToArray());
            string val = item.Value.HasValue ? item.Value.Value.ToString() : "";
            if (!string.IsNullOrWhiteSpace(attrs))
                parts.Add(attrs + " +" + val);
        }

        return string.Join("; ", parts.ToArray());
    }

    private static string BuildExtraJson(JsonElement root)
    {
        string[] handled =
        {
            "name","slug","desc","asi_desc","asi","age","alignment","size","size_raw","speed","speed_desc",
            "languages","vision","traits","subraces","document__slug","document__title","document__license_url","document__url"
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
