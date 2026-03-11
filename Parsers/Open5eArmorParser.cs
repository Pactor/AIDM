using System;
using System.Collections.Generic;
using System.Text.Json;

public static class Open5eArmorParser
{
    public static Open5eArmor ParseFromRawJson(string rawJson)
    {
        if (string.IsNullOrWhiteSpace(rawJson))
            throw new ArgumentNullException("rawJson");

        JsonDocument document = JsonDocument.Parse(rawJson);
        try
        {
            JsonElement root = document.RootElement;
            Open5eArmor model = new Open5eArmor();

            model.Url = ReadString(root, "url");
            model.Key = ReadString(root, "key");
            model.Name = ReadString(root, "name");
            model.Category = ReadString(root, "category");
            model.ArmorClassDisplay = ReadString(root, "ac_display");

            model.GrantsStealthDisadvantage = ReadBool(root, "grants_stealth_disadvantage");
            model.StrengthScoreRequired = ReadNullableInt(root, "strength_score_required");
            model.ArmorClassBase = ReadNullableInt(root, "ac_base");
            model.ArmorClassAddsDexModifier = ReadBool(root, "ac_add_dexmod");
            model.ArmorClassDexModifierCap = ReadNullableInt(root, "ac_cap_dexmod");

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

            model.ExtraJson = BuildExtraJson(root);
            return model;
        }
        finally
        {
            document.Dispose();
        }
    }

    public static Open5eArmorDisplayModel ToDisplayModel(Open5eArmor source)
    {
        Open5eArmorDisplayModel model = new Open5eArmorDisplayModel();
        model.Title = source.Name;
        model.Subtitle = BuildSubtitle(source);

        model.SummaryItems.Add(new Open5eDisplayItem("Armor Class", source.ArmorClassDisplay));
        model.SummaryItems.Add(new Open5eDisplayItem("Category", source.Category));
        model.SummaryItems.Add(new Open5eDisplayItem("Base AC", source.ArmorClassBase.HasValue ? source.ArmorClassBase.Value.ToString() : ""));
        model.SummaryItems.Add(new Open5eDisplayItem("Adds Dex Modifier", BoolText(source.ArmorClassAddsDexModifier)));
        model.SummaryItems.Add(new Open5eDisplayItem("Dex Modifier Cap", source.ArmorClassDexModifierCap.HasValue ? source.ArmorClassDexModifierCap.Value.ToString() : ""));
        model.SummaryItems.Add(new Open5eDisplayItem("Strength Required", source.StrengthScoreRequired.HasValue ? source.StrengthScoreRequired.Value.ToString() : ""));
        model.SummaryItems.Add(new Open5eDisplayItem("Stealth Disadvantage", BoolText(source.GrantsStealthDisadvantage)));
        model.SummaryItems.Add(new Open5eDisplayItem("Source", source.DocumentDisplayName));
        model.SummaryItems.Add(new Open5eDisplayItem("Publisher", source.PublisherName));
        model.SummaryItems.Add(new Open5eDisplayItem("Game System", source.GameSystemName));
        model.SummaryItems.Add(new Open5eDisplayItem("Permalink", source.DocumentPermalink));

        return model;
    }

    private static string BuildSubtitle(Open5eArmor source)
    {
        return string.IsNullOrWhiteSpace(source.Category) ? "Armor" : source.Category + " Armor";
    }

    private static string BoolText(bool value)
    {
        return value ? "Yes" : "No";
    }

    private static string BuildExtraJson(JsonElement root)
    {
        string[] handled =
        {
            "url","key","ac_display","category","document","name","grants_stealth_disadvantage",
            "strength_score_required","ac_base","ac_add_dexmod","ac_cap_dexmod"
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

    private static int? ReadNullableInt(JsonElement element, string propertyName)
    {
        JsonElement property;
        if (!element.TryGetProperty(propertyName, out property))
            return null;

        if (property.ValueKind == JsonValueKind.Null)
            return null;

        int value;
        if (property.ValueKind == JsonValueKind.Number && property.TryGetInt32(out value))
            return value;

        return null;
    }
}
