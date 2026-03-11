using System;
using System.Collections.Generic;
using System.Text.Json;

public static class Open5eMonsterParser
{
    public static Open5eMonster ParseFromRawJson(string rawJson)
    {
        if (string.IsNullOrWhiteSpace(rawJson))
            throw new ArgumentNullException("rawJson");

        JsonDocument document = JsonDocument.Parse(rawJson);
        try
        {
            JsonElement root = document.RootElement;
            Open5eMonster monster = new Open5eMonster();

            monster.Name = ReadString(root, "name");
            monster.Slug = ReadString(root, "slug");
            monster.Description = ReadString(root, "desc");

            monster.Size = ReadString(root, "size");
            monster.Type = ReadString(root, "type");
            monster.Subtype = ReadString(root, "subtype");
            monster.Alignment = ReadString(root, "alignment");
            monster.Group = ReadString(root, "group");

            monster.ArmorClass = ReadInt(root, "armor_class");
            monster.ArmorDescription = ReadString(root, "armor_desc");
            monster.HitPoints = ReadInt(root, "hit_points");
            monster.HitDice = ReadString(root, "hit_dice");

            monster.Strength = ReadInt(root, "strength");
            monster.Dexterity = ReadInt(root, "dexterity");
            monster.Constitution = ReadInt(root, "constitution");
            monster.Intelligence = ReadInt(root, "intelligence");
            monster.Wisdom = ReadInt(root, "wisdom");
            monster.Charisma = ReadInt(root, "charisma");

            monster.StrengthSave = ReadInt(root, "strength_save");
            monster.DexteritySave = ReadInt(root, "dexterity_save");
            monster.ConstitutionSave = ReadInt(root, "constitution_save");
            monster.IntelligenceSave = ReadInt(root, "intelligence_save");
            monster.WisdomSave = ReadInt(root, "wisdom_save");
            monster.CharismaSave = ReadInt(root, "charisma_save");

            monster.Speed = ParseObjectPairs(root, "speed");
            monster.Skills = ParseObjectPairs(root, "skills");

            monster.DamageVulnerabilities = ReadString(root, "damage_vulnerabilities");
            monster.DamageResistances = ReadString(root, "damage_resistances");
            monster.DamageImmunities = ReadString(root, "damage_immunities");
            monster.ConditionImmunities = ReadString(root, "condition_immunities");

            monster.Senses = ReadString(root, "senses");
            monster.Languages = ReadString(root, "languages");
            monster.ChallengeRatingText = ReadString(root, "challenge_rating");
            monster.ChallengeRatingValue = ReadDouble(root, "cr");

            monster.SpecialAbilities = ParseAbilities(root, "special_abilities");
            monster.Actions = ParseAbilities(root, "actions");
            monster.BonusActions = ParseAbilities(root, "bonus_actions");
            monster.Reactions = ParseAbilities(root, "reactions");
            monster.LegendaryDescription = ReadString(root, "legendary_desc");
            monster.LegendaryActions = ParseAbilities(root, "legendary_actions");

            monster.DocumentSlug = ReadString(root, "document__slug");
            monster.DocumentTitle = ReadString(root, "document__title");
            monster.ImageUrl = ReadString(root, "img_main");

            monster.ExtraJson = BuildExtraJson(root);
            return monster;
        }
        finally
        {
            document.Dispose();
        }
    }

    public static Open5eMonsterDisplayModel ToDisplayModel(Open5eMonster source)
    {
        Open5eMonsterDisplayModel model = new Open5eMonsterDisplayModel();
        model.Title = source.Name;
        model.Subtitle = BuildSubtitle(source);

        model.SummaryItems.Add(new Open5eDisplayItem("Size", source.Size));
        model.SummaryItems.Add(new Open5eDisplayItem("Type", source.Type));
        model.SummaryItems.Add(new Open5eDisplayItem("Subtype", source.Subtype));
        model.SummaryItems.Add(new Open5eDisplayItem("Alignment", source.Alignment));
        model.SummaryItems.Add(new Open5eDisplayItem("Challenge Rating", source.ChallengeRatingText));
        model.SummaryItems.Add(new Open5eDisplayItem("Source", source.DocumentTitle));

        model.DefenseItems.Add(new Open5eDisplayItem("Armor Class", FormatArmor(source)));
        model.DefenseItems.Add(new Open5eDisplayItem("Hit Points", FormatHp(source)));
        model.DefenseItems.Add(new Open5eDisplayItem("Damage Vulnerabilities", source.DamageVulnerabilities));
        model.DefenseItems.Add(new Open5eDisplayItem("Damage Resistances", source.DamageResistances));
        model.DefenseItems.Add(new Open5eDisplayItem("Damage Immunities", source.DamageImmunities));
        model.DefenseItems.Add(new Open5eDisplayItem("Condition Immunities", source.ConditionImmunities));

        model.SensesItems.Add(new Open5eDisplayItem("Senses", source.Senses));
        model.SensesItems.Add(new Open5eDisplayItem("Languages", source.Languages));

        model.StatItems.Add(new Open5eDisplayItem("STR", FormatStat(source.Strength)));
        model.StatItems.Add(new Open5eDisplayItem("DEX", FormatStat(source.Dexterity)));
        model.StatItems.Add(new Open5eDisplayItem("CON", FormatStat(source.Constitution)));
        model.StatItems.Add(new Open5eDisplayItem("INT", FormatStat(source.Intelligence)));
        model.StatItems.Add(new Open5eDisplayItem("WIS", FormatStat(source.Wisdom)));
        model.StatItems.Add(new Open5eDisplayItem("CHA", FormatStat(source.Charisma)));

        model.SpeedItems = source.Speed;
        model.SkillItems = source.Skills;
        model.SpecialAbilities = source.SpecialAbilities;
        model.Actions = source.Actions;
        model.BonusActions = source.BonusActions;
        model.Reactions = source.Reactions;
        model.LegendaryDescription = source.LegendaryDescription;
        model.LegendaryActions = source.LegendaryActions;

        return model;
    }

    private static string BuildSubtitle(Open5eMonster source)
    {
        string left = source.Size;
        if (!string.IsNullOrWhiteSpace(source.Type))
            left = string.IsNullOrWhiteSpace(left) ? source.Type : left + " " + source.Type;
        if (!string.IsNullOrWhiteSpace(source.Subtype))
            left += " (" + source.Subtype + ")";
        if (!string.IsNullOrWhiteSpace(source.Alignment))
            left += " • " + source.Alignment;
        return left;
    }

    private static string FormatArmor(Open5eMonster source)
    {
        if (!source.ArmorClass.HasValue)
            return "";
        if (string.IsNullOrWhiteSpace(source.ArmorDescription))
            return source.ArmorClass.Value.ToString();
        return source.ArmorClass.Value.ToString() + " (" + source.ArmorDescription + ")";
    }

    private static string FormatHp(Open5eMonster source)
    {
        if (!source.HitPoints.HasValue)
            return "";
        if (string.IsNullOrWhiteSpace(source.HitDice))
            return source.HitPoints.Value.ToString();
        return source.HitPoints.Value.ToString() + " (" + source.HitDice + ")";
    }

    private static string FormatStat(int? value)
    {
        return value.HasValue ? value.Value.ToString() : "";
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

    private static List<Open5eMonsterAbility> ParseAbilities(JsonElement root, string propertyName)
    {
        List<Open5eMonsterAbility> list = new List<Open5eMonsterAbility>();
        JsonElement arr;
        if (!root.TryGetProperty(propertyName, out arr) || arr.ValueKind != JsonValueKind.Array)
            return list;

        foreach (JsonElement item in arr.EnumerateArray())
        {
            Open5eMonsterAbility ability = new Open5eMonsterAbility();
            ability.Name = ReadString(item, "name");
            ability.Description = ReadString(item, "desc");
            ability.AttackBonus = ReadInt(item, "attack_bonus");
            ability.DamageDice = ReadString(item, "damage_dice");
            list.Add(ability);
        }

        return list;
    }

    private static string BuildExtraJson(JsonElement root)
    {
        string[] handled =
        {
            "slug","desc","name","size","type","subtype","group","alignment","armor_class","armor_desc",
            "hit_points","hit_dice","speed","strength","dexterity","constitution","intelligence","wisdom",
            "charisma","strength_save","dexterity_save","constitution_save","intelligence_save","wisdom_save",
            "charisma_save","perception","skills","damage_vulnerabilities","damage_resistances","damage_immunities",
            "condition_immunities","senses","languages","challenge_rating","cr","actions","bonus_actions","reactions",
            "legendary_desc","legendary_actions","special_abilities","spell_list","page_no","environments","img_main",
            "document__slug","document__title","document__license_url","document__url","v2_converted_path"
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
}
