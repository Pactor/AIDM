using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;

public static class Open5eClassParser
{
    public static Open5eClass ParseFromRawJson(string rawJson)
    {
        if (string.IsNullOrWhiteSpace(rawJson))
            throw new ArgumentNullException("rawJson");

        JsonDocument document = JsonDocument.Parse(rawJson);
        try
        {
            JsonElement root = document.RootElement;
            Open5eClass model = new Open5eClass();

            model.ResourceType = ReadString(root, "resource_type");
            model.Name = ReadString(root, "name");
            model.Slug = ReadString(root, "slug");
            model.DocumentSlug = FirstNonEmpty(ReadString(root, "document_slug"), ReadString(root, "document__slug"));
            model.DocumentTitle = ReadString(root, "document__title");
            model.HitDice = ReadString(root, "hit_dice");
            model.SpellcastingAbility = ReadString(root, "spellcasting_ability");
            model.SubtypesName = ReadString(root, "subtypes_name");
            model.ArmorProficiencies = ReadStringList(root, "prof_armor");
            model.WeaponProficiencies = ReadStringList(root, "prof_weapons");
            model.ToolProficiencies = ReadStringList(root, "prof_tools");
            model.SkillChoices = ReadStringList(root, "prof_skills");
            model.SavingThrows = ReadStringList(root, "prof_saving_throws");
            model.Equipment = ReadStringList(root, "equipment");
            model.EquipmentOptions = ReadStringList(root, "equipment_options");

            string desc = ReadString(root, "desc");
            if (!string.IsNullOrWhiteSpace(desc))
                model.DescriptionSections = ParseMarkdownSections(desc);

            string table = ReadString(root, "table");
            if (!string.IsNullOrWhiteSpace(table))
                model.LevelProgression = ParseMarkdownTable(table);

            model.Archetypes = ParseArchetypes(root);
            model.ExtraJson = BuildExtraJson(root);
            return model;
        }
        finally
        {
            document.Dispose();
        }
    }

    public static Open5eClassDisplayModel ToDisplayModel(Open5eClass source)
    {
        Open5eClassDisplayModel model = new Open5eClassDisplayModel();
        model.Title = source.Name;
        model.Subtitle = source.SubtypesName;

        model.SummaryItems.Add(new Open5eDisplayItem("Hit Dice", source.HitDice));
        model.SummaryItems.Add(new Open5eDisplayItem("Spellcasting Ability", source.SpellcastingAbility));
        model.SummaryItems.Add(new Open5eDisplayItem("Saving Throws", JoinList(source.SavingThrows)));

        model.ProficiencyItems.Add(new Open5eDisplayItem("Armor", JoinList(source.ArmorProficiencies)));
        model.ProficiencyItems.Add(new Open5eDisplayItem("Weapons", JoinList(source.WeaponProficiencies)));
        model.ProficiencyItems.Add(new Open5eDisplayItem("Tools", JoinList(source.ToolProficiencies)));
        model.ProficiencyItems.Add(new Open5eDisplayItem("Skills", JoinList(source.SkillChoices)));

        model.EquipmentItems.Add(new Open5eDisplayItem("Starting Equipment", JoinList(source.Equipment, "; ")));
        model.EquipmentItems.Add(new Open5eDisplayItem("Equipment Options", JoinList(source.EquipmentOptions, "; ")));

        model.DescriptionSections = source.DescriptionSections;
        model.LevelProgression = source.LevelProgression;
        model.Archetypes = source.Archetypes;
        return model;
    }

    private static List<Open5eArchetype> ParseArchetypes(JsonElement root)
    {
        List<Open5eArchetype> list = new List<Open5eArchetype>();
        JsonElement archetypes;
        if (!root.TryGetProperty("archetypes", out archetypes))
            return list;
        if (archetypes.ValueKind != JsonValueKind.Array)
            return list;

        foreach (JsonElement item in archetypes.EnumerateArray())
        {
            Open5eArchetype entry = new Open5eArchetype();
            entry.Name = ReadString(item, "name");
            entry.Slug = ReadString(item, "slug");
            entry.RawDescription = ReadString(item, "desc");
            entry.Sections = ParseMarkdownSections(entry.RawDescription);
            list.Add(entry);
        }

        return list;
    }

    private static List<Open5eClassSection> ParseMarkdownSections(string markdown)
    {
        List<Open5eClassSection> sections = new List<Open5eClassSection>();
        if (string.IsNullOrWhiteSpace(markdown))
            return sections;

        string normalized = markdown.Replace("\r\n", "\n").Replace("\r", "\n");
        string[] lines = normalized.Split('\n');

        Open5eClassSection current = new Open5eClassSection();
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
                current = new Open5eClassSection();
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

    private static Open5eClassTable ParseMarkdownTable(string markdown)
    {
        Open5eClassTable table = new Open5eClassTable();
        if (string.IsNullOrWhiteSpace(markdown))
            return table;

        string normalized = markdown.Replace("\r\n", "\n").Replace("\r", "\n");
        string[] lines = normalized.Split('\n');
        int rowIndex = 0;

        for (int i = 0; i < lines.Length; i++)
        {
            string line = (lines[i] ?? "").Trim();
            if (string.IsNullOrWhiteSpace(line) || !line.StartsWith("|"))
                continue;
            if (line.IndexOf("---", StringComparison.OrdinalIgnoreCase) >= 0)
                continue;

            List<string> cells = SplitMarkdownRow(line);
            if (cells.Count == 0)
                continue;

            if (rowIndex == 0)
                table.Headers.AddRange(cells);
            else
            {
                Open5eClassTableRow row = new Open5eClassTableRow();
                row.Cells.AddRange(cells);
                table.Rows.Add(row);
            }

            rowIndex++;
        }

        return table;
    }

    private static List<string> SplitMarkdownRow(string line)
    {
        List<string> list = new List<string>();
        string trimmed = line.Trim();

        if (trimmed.StartsWith("|"))
            trimmed = trimmed.Substring(1);
        if (trimmed.EndsWith("|"))
            trimmed = trimmed.Substring(0, trimmed.Length - 1);

        string[] parts = trimmed.Split('|');
        for (int i = 0; i < parts.Length; i++)
            list.Add(parts[i].Trim());

        return list;
    }

    private static void FinalizeSection(Open5eClassSection current, StringBuilder body, List<Open5eClassSection> sections)
    {
        current.Body = body.ToString().Trim();
        if (string.IsNullOrWhiteSpace(current.Heading) && string.IsNullOrWhiteSpace(current.Body) && current.BulletPoints.Count == 0)
            return;
        sections.Add(current);
    }

    private static bool IsHeading(string line)
    {
        return line.StartsWith("#") || line.StartsWith("**_") || line.StartsWith("**");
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
            return list;
        }

        if (property.ValueKind == JsonValueKind.String)
        {
            string value = property.GetString() ?? "";
            if (value.IndexOf(",") >= 0)
            {
                string[] parts = value.Split(',');
                for (int i = 0; i < parts.Length; i++)
                {
                    string item = parts[i].Trim();
                    if (item.Length > 0)
                        list.Add(item);
                }
            }
            else if (value.Length > 0)
                list.Add(value);
        }

        return list;
    }

    private static string BuildExtraJson(JsonElement root)
    {
        string[] handled =
        {
            "resource_type","name","slug","document_slug","document__slug","document__title",
            "hit_dice","spellcasting_ability","subtypes_name","prof_armor","prof_weapons",
            "prof_tools","prof_skills","prof_saving_throws","equipment","equipment_options",
            "desc","table","archetypes"
        };

        Dictionary<string, JsonElement> leftovers = new Dictionary<string, JsonElement>();
        foreach (JsonProperty prop in root.EnumerateObject())
        {
            if (Array.IndexOf(handled, prop.Name) < 0)
                leftovers[prop.Name] = prop.Value;
        }

        return JsonSerializer.Serialize(leftovers, new JsonSerializerOptions { WriteIndented = true });
    }

    private static string JoinList(List<string> list)
    {
        return JoinList(list, ", ");
    }

    private static string JoinList(List<string> list, string separator)
    {
        if (list == null || list.Count == 0)
            return "";
        return string.Join(separator, list.ToArray());
    }

    private static string FirstNonEmpty(params string[] values)
    {
        for (int i = 0; i < values.Length; i++)
        {
            if (!string.IsNullOrWhiteSpace(values[i]))
                return values[i];
        }
        return "";
    }
}
