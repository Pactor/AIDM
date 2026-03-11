using System;
using System.Collections.Generic;
using System.Text.Json;

public static class Open5eWeaponParser
{
    public static Open5eWeapon ParseFromRawJson(string rawJson)
    {
        if (string.IsNullOrWhiteSpace(rawJson))
            throw new ArgumentNullException("rawJson");

        JsonDocument document = JsonDocument.Parse(rawJson);
        try
        {
            JsonElement root = document.RootElement;
            Open5eWeapon model = new Open5eWeapon();

            model.Url = ReadString(root, "url");
            model.Key = ReadString(root, "key");
            model.Name = ReadString(root, "name");
            model.DamageDice = ReadString(root, "damage_dice");
            model.DistanceUnit = ReadString(root, "distance_unit");
            model.Range = ReadDouble(root, "range");
            model.LongRange = ReadDouble(root, "long_range");
            model.IsSimple = ReadBool(root, "is_simple");
            model.IsImprovised = ReadBool(root, "is_improvised");

            JsonElement damageType;
            if (root.TryGetProperty("damage_type", out damageType) && damageType.ValueKind == JsonValueKind.Object)
            {
                model.DamageTypeName = ReadString(damageType, "name");
                model.DamageTypeKey = ReadString(damageType, "key");
                model.DamageTypeUrl = ReadString(damageType, "url");
            }

            JsonElement doc;
            if (root.TryGetProperty("document", out doc) && doc.ValueKind == JsonValueKind.Object)
            {
                model.DocumentName = ReadString(doc, "name");
                model.DocumentDisplayName = ReadString(doc, "display_name");
                model.DocumentKey = ReadString(doc, "key");
                model.DocumentPermalink = ReadString(doc, "permalink");

                JsonElement publisher;
                if (doc.TryGetProperty("publisher", out publisher) && publisher.ValueKind == JsonValueKind.Object)
                    model.PublisherName = ReadString(publisher, "name");

                JsonElement gamesystem;
                if (doc.TryGetProperty("gamesystem", out gamesystem) && gamesystem.ValueKind == JsonValueKind.Object)
                    model.GameSystemName = ReadString(gamesystem, "name");
            }

            JsonElement properties;
            if (root.TryGetProperty("properties", out properties) && properties.ValueKind == JsonValueKind.Array)
            {
                foreach (JsonElement item in properties.EnumerateArray())
                {
                    Open5eWeaponProperty prop = new Open5eWeaponProperty();

                    JsonElement property;
                    if (item.TryGetProperty("property", out property) && property.ValueKind == JsonValueKind.Object)
                    {
                        prop.Name = ReadString(property, "name");
                        prop.Type = ReadString(property, "type");
                        prop.Url = ReadString(property, "url");
                        prop.Description = ReadString(property, "desc");
                    }

                    prop.Detail = ReadString(item, "detail");
                    model.Properties.Add(prop);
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

    public static Open5eWeaponDisplayModel ToDisplayModel(Open5eWeapon source)
    {
        Open5eWeaponDisplayModel model = new Open5eWeaponDisplayModel();
        model.Title = source.Name;
        model.Subtitle = source.IsSimple ? "Simple Weapon" : "Martial Weapon";

        model.SummaryItems.Add(new Open5eDisplayItem("Damage Dice", source.DamageDice));
        model.SummaryItems.Add(new Open5eDisplayItem("Damage Type", source.DamageTypeName));
        model.SummaryItems.Add(new Open5eDisplayItem("Range", FormatRange(source)));
        model.SummaryItems.Add(new Open5eDisplayItem("Distance Unit", source.DistanceUnit));
        model.SummaryItems.Add(new Open5eDisplayItem("Simple Weapon", BoolText(source.IsSimple)));
        model.SummaryItems.Add(new Open5eDisplayItem("Improvised Weapon", BoolText(source.IsImprovised)));
        model.SummaryItems.Add(new Open5eDisplayItem("Source", source.DocumentDisplayName));
        model.SummaryItems.Add(new Open5eDisplayItem("Publisher", source.PublisherName));
        model.SummaryItems.Add(new Open5eDisplayItem("Game System", source.GameSystemName));
        model.SummaryItems.Add(new Open5eDisplayItem("Permalink", source.DocumentPermalink));

        model.Properties = source.Properties;
        return model;
    }

    private static string FormatRange(Open5eWeapon source)
    {
        if (!source.Range.HasValue && !source.LongRange.HasValue)
            return "";

        if (source.Range.GetValueOrDefault() == 0 && source.LongRange.GetValueOrDefault() == 0)
            return "Melee";

        if (source.LongRange.HasValue && source.LongRange.Value > 0)
            return source.Range.GetValueOrDefault().ToString() + " / " + source.LongRange.Value.ToString();

        return source.Range.GetValueOrDefault().ToString();
    }

    private static string BoolText(bool value)
    {
        return value ? "Yes" : "No";
    }

    private static string BuildExtraJson(JsonElement root)
    {
        string[] handled =
        {
            "url","key","document","properties","damage_type","distance_unit","name",
            "damage_dice","range","long_range","is_simple","is_improvised"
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

    private static double? ReadDouble(JsonElement element, string propertyName)
    {
        JsonElement property;
        if (!element.TryGetProperty(propertyName, out property))
            return null;

        double value;
        if (property.ValueKind == JsonValueKind.Number && property.TryGetDouble(out value))
            return value;

        return null;
    }

    private static bool ReadBool(JsonElement element, string propertyName)
    {
        JsonElement property;
        if (!element.TryGetProperty(propertyName, out property))
            return false;

        if (property.ValueKind == JsonValueKind.True)
            return true;
        if (property.ValueKind == JsonValueKind.False)
            return false;

        return false;
    }
}
