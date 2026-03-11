using System.Collections.Generic;

public sealed class SpellInfo
{
    public string Name { get; set; }
    public string Slug { get; set; }
    public int Level { get; set; }
    public string School { get; set; }
    public string CastingTime { get; set; }
    public string RangeText { get; set; }
    public string Duration { get; set; }
    public bool Ritual { get; set; }
    public bool Concentration { get; set; }
    public bool Verbal { get; set; }
    public bool Somatic { get; set; }
    public bool Material { get; set; }
    public bool MaterialConsumed { get; set; }
    public string MaterialSpecified { get; set; }
    public string TargetType { get; set; }
    public int? TargetCount { get; set; }
    public bool AttackRoll { get; set; }
    public string SavingThrowAbility { get; set; }
    public string DamageRoll { get; set; }
    public List<string> DamageTypes { get; set; }
    public List<string> Classes { get; set; }
    public string Description { get; set; }
    public string HigherLevel { get; set; }
    public string RawJson { get; set; }

    public SpellInfo()
    {
        DamageTypes = new List<string>();
        Classes = new List<string>();
    }
}

public sealed class SpellFilter
{
    public string ClassName { get; set; }
    public int? Level { get; set; }
    public string School { get; set; }
    public string TargetType { get; set; }
}

public sealed class SpellListItem
{
    public string Name { get; set; }
    public string Slug { get; set; }
    public int Level { get; set; }
    public string School { get; set; }
    public string CastingTime { get; set; }
    public string RangeText { get; set; }
    public string Duration { get; set; }
    public bool Ritual { get; set; }
    public bool Concentration { get; set; }
}

public sealed class SpellIndexStatus
{
    public int SpellCount { get; set; }
    public List<string> Classes { get; set; }
    public List<string> Schools { get; set; }
    public List<string> TargetTypes { get; set; }

    public SpellIndexStatus()
    {
        Classes = new List<string>();
        Schools = new List<string>();
        TargetTypes = new List<string>();
    }
}
