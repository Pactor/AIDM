using System;
using System.Collections.Generic;

public class Open5eSpell
{
    public string ResourceType { get; set; }
    public string Name { get; set; }
    public string Key { get; set; }
    public string Url { get; set; }
    public string DocumentName { get; set; }
    public string DocumentKey { get; set; }
    public string GameSystemName { get; set; }
    public string PublisherName { get; set; }
    public int Level { get; set; }
    public string SchoolName { get; set; }
    public string Description { get; set; }
    public string HigherLevelText { get; set; }
    public string CastingTime { get; set; }
    public bool Ritual { get; set; }
    public bool Concentration { get; set; }
    public string Duration { get; set; }
    public string RangeText { get; set; }
    public double? RangeValue { get; set; }
    public string RangeUnit { get; set; }
    public bool Verbal { get; set; }
    public bool Somatic { get; set; }
    public bool Material { get; set; }
    public string MaterialSpecified { get; set; }
    public decimal? MaterialCost { get; set; }
    public bool MaterialConsumed { get; set; }
    public string TargetType { get; set; }
    public int? TargetCount { get; set; }
    public string SavingThrowAbility { get; set; }
    public bool AttackRoll { get; set; }
    public string DamageRoll { get; set; }
    public List<string> DamageTypes { get; set; }
    public string ShapeType { get; set; }
    public double? ShapeSize { get; set; }
    public string ShapeSizeUnit { get; set; }
    public List<string> ClassNames { get; set; }
    public List<Open5eSpellCastingOption> CastingOptions { get; set; }
    public string ExtraJson { get; set; }
    public string SpellTier { get; set; }
    public bool IsCantrip { get; set; }
    public Open5eSpell()
    {
        DamageTypes = new List<string>();
        ClassNames = new List<string>();
        CastingOptions = new List<Open5eSpellCastingOption>();
        ExtraJson = "";
    }
}

public class Open5eSpellCastingOption
{
    public string Type { get; set; }
    public string DamageRoll { get; set; }
    public int? TargetCount { get; set; }
    public string Duration { get; set; }
    public string Range { get; set; }
    public bool? Concentration { get; set; }
    public string ShapeSize { get; set; }
    public string Description { get; set; }
}

public class Open5eSpellDisplayModel
{
    public string Title { get; set; }
    public string Subtitle { get; set; }
    public List<Open5eDisplayItem> SummaryItems { get; set; }
    public List<Open5eDisplayItem> ComponentItems { get; set; }
    public List<Open5eDisplayItem> MechanicsItems { get; set; }
    public string Description { get; set; }
    public string HigherLevelText { get; set; }
    public List<string> ClassNames { get; set; }
    public List<Open5eSpellCastingOption> CastingOptions { get; set; }
    public bool IsCantrip { get; set; }
    public Open5eSpellDisplayModel()
    {
        SummaryItems = new List<Open5eDisplayItem>();
        ComponentItems = new List<Open5eDisplayItem>();
        MechanicsItems = new List<Open5eDisplayItem>();
        ClassNames = new List<string>();
        CastingOptions = new List<Open5eSpellCastingOption>();
    }
}
