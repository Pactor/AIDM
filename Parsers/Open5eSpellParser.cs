using System;
using System.Collections.Generic;
using System.Text.Json;

public static class Open5eSpellParser
{
    public static Open5eSpell ParseFromRawJson(string rawJson)
    {
        if (string.IsNullOrWhiteSpace(rawJson))
            throw new ArgumentNullException("rawJson");

        JsonDocument document = JsonDocument.Parse(rawJson);
        try
        {
            JsonElement root = document.RootElement;
            Open5eSpell spell = new Open5eSpell();

            spell.ResourceType = "spells";
            spell.Name = ReadString(root, "name");
            spell.Key = ReadString(root, "key");
            spell.Url = ReadString(root, "url");

            JsonElement doc;
            if (root.TryGetProperty("document", out doc) && doc.ValueKind == JsonValueKind.Object)
            {
                spell.DocumentName = ReadString(doc, "name");
                spell.DocumentKey = ReadString(doc, "key");

                JsonElement publisher;
                if (doc.TryGetProperty("publisher", out publisher) && publisher.ValueKind == JsonValueKind.Object)
                    spell.PublisherName = ReadString(publisher, "name");

                JsonElement gameSystem;
                if (doc.TryGetProperty("gamesystem", out gameSystem) && gameSystem.ValueKind == JsonValueKind.Object)
                    spell.GameSystemName = ReadString(gameSystem, "name");
            }

            string levelRaw = ReadString(root, "level");

            spell.IsCantrip = false;
            spell.Level = -1;
            spell.SpellTier = "";

            if (!string.IsNullOrWhiteSpace(levelRaw))
            {
                string normalized = levelRaw.Trim();

                if (string.Equals(normalized, "Cantrip", StringComparison.OrdinalIgnoreCase))
                {
                    spell.IsCantrip = true;
                    spell.Level = -1;
                    spell.SpellTier = "Cantrip";
                }
                else
                {
                    string digits = new string(normalized.Where(char.IsDigit).ToArray());

                    int parsedLevel;
                    if (int.TryParse(digits, out parsedLevel))
                    {
                        spell.Level = parsedLevel;
                        spell.SpellTier = "Level " + parsedLevel.ToString();
                    }
                    else
                    {
                        spell.Level = -1;
                        spell.SpellTier = normalized;
                    }
                }
            }
            else
            {
                int? numericLevel = ReadInt(root, "level");
                spell.Level = numericLevel ?? -1;
                spell.SpellTier = "Level " + spell.Level.ToString();
            }
            JsonElement school;
            if (root.TryGetProperty("school", out school) && school.ValueKind == JsonValueKind.Object)
                spell.SchoolName = ReadString(school, "name");

            spell.Description = ReadString(root, "desc");
            spell.HigherLevelText = ReadString(root, "higher_level");
            spell.CastingTime = ReadString(root, "casting_time");
            spell.Ritual = ReadBool(root, "ritual");
            spell.Concentration = ReadBool(root, "concentration");
            spell.Duration = ReadString(root, "duration");

            spell.RangeText = ReadString(root, "range_text");
            spell.RangeValue = ReadDouble(root, "range");
            spell.RangeUnit = ReadString(root, "range_unit");

            spell.Verbal = ReadBool(root, "verbal");
            spell.Somatic = ReadBool(root, "somatic");
            spell.Material = ReadBool(root, "material");
            spell.MaterialSpecified = ReadString(root, "material_specified");
            spell.MaterialCost = ReadDecimal(root, "material_cost");
            spell.MaterialConsumed = ReadBool(root, "material_consumed");

            spell.TargetType = ReadString(root, "target_type");
            spell.TargetCount = ReadInt(root, "target_count");
            spell.SavingThrowAbility = ReadString(root, "saving_throw_ability");
            spell.AttackRoll = ReadBool(root, "attack_roll");
            spell.DamageRoll = ReadString(root, "damage_roll");
            spell.DamageTypes = ReadStringList(root, "damage_types");

            spell.ShapeType = ReadString(root, "shape_type");
            spell.ShapeSize = ReadDouble(root, "shape_size");
            spell.ShapeSizeUnit = ReadString(root, "shape_size_unit");

            spell.ClassNames = ParseClassNames(root);
            spell.CastingOptions = ParseCastingOptions(root);
            spell.ExtraJson = BuildExtraJson(root);

            return spell;
        }
        finally
        {
            document.Dispose();
        }
    }

    public static Open5eSpellDisplayModel ToDisplayModel(Open5eSpell source)
    {
        Open5eSpellDisplayModel model = new Open5eSpellDisplayModel();
        model.Title = source.Name;
        model.Subtitle = BuildSubtitle(source);

        model.SummaryItems.Add(new Open5eDisplayItem("Level", source.Level.ToString()));
        model.SummaryItems.Add(new Open5eDisplayItem("School", source.SchoolName));
        model.SummaryItems.Add(new Open5eDisplayItem("Casting Time", source.CastingTime));
        model.SummaryItems.Add(new Open5eDisplayItem("Range", source.RangeText));
        model.SummaryItems.Add(new Open5eDisplayItem("Duration", source.Duration));
        model.SummaryItems.Add(new Open5eDisplayItem("Ritual", BoolText(source.Ritual)));
        model.SummaryItems.Add(new Open5eDisplayItem("Concentration", BoolText(source.Concentration)));

        model.ComponentItems.Add(new Open5eDisplayItem("Verbal", BoolText(source.Verbal)));
        model.ComponentItems.Add(new Open5eDisplayItem("Somatic", BoolText(source.Somatic)));
        model.ComponentItems.Add(new Open5eDisplayItem("Material", BoolText(source.Material)));
        model.ComponentItems.Add(new Open5eDisplayItem("Material Specified", source.MaterialSpecified));
        model.ComponentItems.Add(new Open5eDisplayItem("Material Cost", source.MaterialCost.HasValue ? source.MaterialCost.Value.ToString() : ""));
        model.ComponentItems.Add(new Open5eDisplayItem("Material Consumed", BoolText(source.MaterialConsumed)));

        model.MechanicsItems.Add(new Open5eDisplayItem("Target Type", source.TargetType));
        model.MechanicsItems.Add(new Open5eDisplayItem("Target Count", source.TargetCount.HasValue ? source.TargetCount.Value.ToString() : ""));
        model.MechanicsItems.Add(new Open5eDisplayItem("Saving Throw", source.SavingThrowAbility));
        model.MechanicsItems.Add(new Open5eDisplayItem("Attack Roll", BoolText(source.AttackRoll)));
        model.MechanicsItems.Add(new Open5eDisplayItem("Damage Roll", source.DamageRoll));
        model.MechanicsItems.Add(new Open5eDisplayItem("Damage Types", JoinList(source.DamageTypes)));
        model.MechanicsItems.Add(new Open5eDisplayItem("Shape Type", source.ShapeType));
        model.MechanicsItems.Add(new Open5eDisplayItem("Shape Size", FormatShape(source)));

        model.Description = source.Description;
        model.HigherLevelText = source.HigherLevelText;
        model.ClassNames = source.ClassNames;
        model.CastingOptions = source.CastingOptions;
       // model.IsCantrip = source.IsCantrip;
        
        return model;
    }

    private static List<string> ParseClassNames(JsonElement root)
    {
        List<string> list = new List<string>();
        JsonElement classes;
        if (!root.TryGetProperty("classes", out classes) || classes.ValueKind != JsonValueKind.Array)
            return list;

        foreach (JsonElement item in classes.EnumerateArray())
        {
            if (item.ValueKind == JsonValueKind.Object)
                list.Add(ReadString(item, "name"));
            else if (item.ValueKind == JsonValueKind.String)
                list.Add(item.GetString() ?? "");
        }

        return list;
    }

    private static List<Open5eSpellCastingOption> ParseCastingOptions(JsonElement root)
    {
        List<Open5eSpellCastingOption> list = new List<Open5eSpellCastingOption>();
        JsonElement options;
        if (!root.TryGetProperty("casting_options", out options) || options.ValueKind != JsonValueKind.Array)
            return list;

        foreach (JsonElement item in options.EnumerateArray())
        {
            Open5eSpellCastingOption option = new Open5eSpellCastingOption();
            option.Type = ReadString(item, "type");
            option.DamageRoll = ReadString(item, "damage_roll");
            option.TargetCount = ReadInt(item, "target_count");
            option.Duration = ReadString(item, "duration");
            option.Range = ReadString(item, "range");
            option.Concentration = ReadNullableBool(item, "concentration");
            option.ShapeSize = ReadString(item, "shape_size");
            option.Description = ReadString(item, "desc");
            list.Add(option);
        }

        return list;
    }

    private static string BuildExtraJson(JsonElement root)
    {
        string[] handled =
        {
            "url","document","key","casting_options","school","classes","range_unit","shape_size_unit",
            "name","desc","level","higher_level","target_type","range_text","range","ritual","casting_time",
            "reaction_condition","verbal","somatic","material","material_specified","material_cost",
            "material_consumed","target_count","saving_throw_ability","attack_roll","damage_roll",
            "damage_types","duration","shape_type","shape_size","concentration"
        };

        Dictionary<string, JsonElement> leftovers = new Dictionary<string, JsonElement>();
        foreach (JsonProperty prop in root.EnumerateObject())
        {
            if (Array.IndexOf(handled, prop.Name) < 0)
                leftovers[prop.Name] = prop.Value;
        }

        return JsonSerializer.Serialize(leftovers, new JsonSerializerOptions { WriteIndented = true });
    }

    private static string BuildSubtitle(Open5eSpell source)
    {
        string levelText = source.IsCantrip ? "Cantrip" : "Level " + source.Level.ToString();
        if (string.IsNullOrWhiteSpace(source.SchoolName))
            return levelText;
        return levelText + " " + source.SchoolName;
    }

    private static string FormatShape(Open5eSpell source)
    {
        if (string.IsNullOrWhiteSpace(source.ShapeType) && !source.ShapeSize.HasValue)
            return "";
        if (source.ShapeSize.HasValue && !string.IsNullOrWhiteSpace(source.ShapeSizeUnit))
            return source.ShapeType + " " + source.ShapeSize.Value.ToString() + " " + source.ShapeSizeUnit;
        if (source.ShapeSize.HasValue)
            return source.ShapeType + " " + source.ShapeSize.Value.ToString();
        return source.ShapeType;
    }

    private static string BoolText(bool value)
    {
        return value ? "Yes" : "No";
    }

    private static string JoinList(List<string> list)
    {
        if (list == null || list.Count == 0)
            return "";
        return string.Join(", ", list.ToArray());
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

    private static List<string> ReadStringList(JsonElement element, string propertyName)
    {
        List<string> list = new List<string>();
        JsonElement property;
        if (!element.TryGetProperty(propertyName, out property))
            return list;

        if (property.ValueKind == JsonValueKind.Array)
        {
            foreach (JsonElement item in property.EnumerateArray())
            {
                if (item.ValueKind == JsonValueKind.String)
                    list.Add(item.GetString() ?? "");
                else
                    list.Add(item.ToString());
            }
        }

        return list;
    }

    private static int? ReadInt(JsonElement element, string propertyName)
    {
        JsonElement property;
        if (!element.TryGetProperty(propertyName, out property))
            return null;

        int value;
        if (property.ValueKind == JsonValueKind.Number && property.TryGetInt32(out value))
            return value;

        return null;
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

    private static decimal? ReadDecimal(JsonElement element, string propertyName)
    {
        JsonElement property;
        if (!element.TryGetProperty(propertyName, out property))
            return null;

        decimal value;
        if (property.ValueKind == JsonValueKind.Number && property.TryGetDecimal(out value))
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

    private static bool? ReadNullableBool(JsonElement element, string propertyName)
    {
        JsonElement property;
        if (!element.TryGetProperty(propertyName, out property))
            return null;
        if (property.ValueKind == JsonValueKind.True)
            return true;
        if (property.ValueKind == JsonValueKind.False)
            return false;
        if (property.ValueKind == JsonValueKind.Null)
            return null;
        return null;
    }
}
