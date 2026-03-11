using System;
using System.Collections.Generic;

public class Open5eClass
{
    public string ResourceType { get; set; }
    public string Name { get; set; }
    public string Slug { get; set; }
    public string DocumentSlug { get; set; }
    public string DocumentTitle { get; set; }
    public string HitDice { get; set; }
    public string SpellcastingAbility { get; set; }
    public string SubtypesName { get; set; }
    public List<string> ArmorProficiencies { get; set; }
    public List<string> WeaponProficiencies { get; set; }
    public List<string> ToolProficiencies { get; set; }
    public List<string> SkillChoices { get; set; }
    public List<string> SavingThrows { get; set; }
    public List<string> Equipment { get; set; }
    public List<string> EquipmentOptions { get; set; }
    public List<Open5eClassSection> DescriptionSections { get; set; }
    public Open5eClassTable LevelProgression { get; set; }
    public List<Open5eArchetype> Archetypes { get; set; }
    public string ExtraJson { get; set; }

    public Open5eClass()
    {
        ArmorProficiencies = new List<string>();
        WeaponProficiencies = new List<string>();
        ToolProficiencies = new List<string>();
        SkillChoices = new List<string>();
        SavingThrows = new List<string>();
        Equipment = new List<string>();
        EquipmentOptions = new List<string>();
        DescriptionSections = new List<Open5eClassSection>();
        LevelProgression = new Open5eClassTable();
        Archetypes = new List<Open5eArchetype>();
        ExtraJson = "";
    }
}

public class Open5eArchetype
{
    public string Name { get; set; }
    public string Slug { get; set; }
    public string RawDescription { get; set; }
    public List<Open5eClassSection> Sections { get; set; }

    public Open5eArchetype()
    {
        Sections = new List<Open5eClassSection>();
    }
}

public class Open5eClassSection
{
    public string Heading { get; set; }
    public string Body { get; set; }
    public List<string> BulletPoints { get; set; }

    public Open5eClassSection()
    {
        BulletPoints = new List<string>();
    }
}

public class Open5eClassTable
{
    public List<string> Headers { get; set; }
    public List<Open5eClassTableRow> Rows { get; set; }

    public Open5eClassTable()
    {
        Headers = new List<string>();
        Rows = new List<Open5eClassTableRow>();
    }
}

public class Open5eClassTableRow
{
    public List<string> Cells { get; set; }

    public Open5eClassTableRow()
    {
        Cells = new List<string>();
    }
}

public class Open5eClassDisplayModel
{
    public string Title { get; set; }
    public string Subtitle { get; set; }
    public List<Open5eDisplayItem> SummaryItems { get; set; }
    public List<Open5eDisplayItem> ProficiencyItems { get; set; }
    public List<Open5eDisplayItem> EquipmentItems { get; set; }
    public List<Open5eClassSection> DescriptionSections { get; set; }
    public Open5eClassTable LevelProgression { get; set; }
    public List<Open5eArchetype> Archetypes { get; set; }

    public Open5eClassDisplayModel()
    {
        SummaryItems = new List<Open5eDisplayItem>();
        ProficiencyItems = new List<Open5eDisplayItem>();
        EquipmentItems = new List<Open5eDisplayItem>();
        DescriptionSections = new List<Open5eClassSection>();
        LevelProgression = new Open5eClassTable();
        Archetypes = new List<Open5eArchetype>();
    }
}

public class Open5eDisplayItem
{
    public string Label { get; set; }
    public string Value { get; set; }

    public Open5eDisplayItem()
    {
    }

    public Open5eDisplayItem(string label, string value)
    {
        Label = label;
        Value = value;
    }
}
