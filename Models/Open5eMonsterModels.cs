using System;
using System.Collections.Generic;

public class Open5eMonster
{
    public string Name { get; set; }
    public string Slug { get; set; }
    public string Description { get; set; }

    public string Size { get; set; }
    public string Type { get; set; }
    public string Subtype { get; set; }
    public string Alignment { get; set; }
    public string Group { get; set; }

    public int? ArmorClass { get; set; }
    public string ArmorDescription { get; set; }
    public int? HitPoints { get; set; }
    public string HitDice { get; set; }

    public int? Strength { get; set; }
    public int? Dexterity { get; set; }
    public int? Constitution { get; set; }
    public int? Intelligence { get; set; }
    public int? Wisdom { get; set; }
    public int? Charisma { get; set; }

    public int? StrengthSave { get; set; }
    public int? DexteritySave { get; set; }
    public int? ConstitutionSave { get; set; }
    public int? IntelligenceSave { get; set; }
    public int? WisdomSave { get; set; }
    public int? CharismaSave { get; set; }

    public List<Open5eKeyValue> Speed { get; set; }
    public List<Open5eKeyValue> Skills { get; set; }

    public string DamageVulnerabilities { get; set; }
    public string DamageResistances { get; set; }
    public string DamageImmunities { get; set; }
    public string ConditionImmunities { get; set; }

    public string Senses { get; set; }
    public string Languages { get; set; }
    public string ChallengeRatingText { get; set; }
    public double? ChallengeRatingValue { get; set; }

    public List<Open5eMonsterAbility> SpecialAbilities { get; set; }
    public List<Open5eMonsterAbility> Actions { get; set; }
    public List<Open5eMonsterAbility> BonusActions { get; set; }
    public List<Open5eMonsterAbility> Reactions { get; set; }
    public string LegendaryDescription { get; set; }
    public List<Open5eMonsterAbility> LegendaryActions { get; set; }

    public string DocumentSlug { get; set; }
    public string DocumentTitle { get; set; }
    public string ImageUrl { get; set; }

    public string ExtraJson { get; set; }

    public Open5eMonster()
    {
        Speed = new List<Open5eKeyValue>();
        Skills = new List<Open5eKeyValue>();
        SpecialAbilities = new List<Open5eMonsterAbility>();
        Actions = new List<Open5eMonsterAbility>();
        BonusActions = new List<Open5eMonsterAbility>();
        Reactions = new List<Open5eMonsterAbility>();
        LegendaryActions = new List<Open5eMonsterAbility>();
        ExtraJson = "";
    }
}

public class Open5eMonsterAbility
{
    public string Name { get; set; }
    public string Description { get; set; }
    public int? AttackBonus { get; set; }
    public string DamageDice { get; set; }
}

public class Open5eKeyValue
{
    public string Key { get; set; }
    public string Value { get; set; }

    public Open5eKeyValue()
    {
    }

    public Open5eKeyValue(string key, string value)
    {
        Key = key;
        Value = value;
    }
}

public class Open5eMonsterDisplayModel
{
    public string Title { get; set; }
    public string Subtitle { get; set; }

    public List<Open5eDisplayItem> SummaryItems { get; set; }
    public List<Open5eDisplayItem> DefenseItems { get; set; }
    public List<Open5eDisplayItem> SensesItems { get; set; }

    public List<Open5eDisplayItem> StatItems { get; set; }
    public List<Open5eKeyValue> SpeedItems { get; set; }
    public List<Open5eKeyValue> SkillItems { get; set; }

    public List<Open5eMonsterAbility> SpecialAbilities { get; set; }
    public List<Open5eMonsterAbility> Actions { get; set; }
    public List<Open5eMonsterAbility> BonusActions { get; set; }
    public List<Open5eMonsterAbility> Reactions { get; set; }
    public string LegendaryDescription { get; set; }
    public List<Open5eMonsterAbility> LegendaryActions { get; set; }

    public Open5eMonsterDisplayModel()
    {
        SummaryItems = new List<Open5eDisplayItem>();
        DefenseItems = new List<Open5eDisplayItem>();
        SensesItems = new List<Open5eDisplayItem>();
        StatItems = new List<Open5eDisplayItem>();
        SpeedItems = new List<Open5eKeyValue>();
        SkillItems = new List<Open5eKeyValue>();
        SpecialAbilities = new List<Open5eMonsterAbility>();
        Actions = new List<Open5eMonsterAbility>();
        BonusActions = new List<Open5eMonsterAbility>();
        Reactions = new List<Open5eMonsterAbility>();
        LegendaryActions = new List<Open5eMonsterAbility>();
    }
}
