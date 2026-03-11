using System;
using System.Collections.Generic;

public class Open5eArmor
{
    public string Url { get; set; }
    public string Key { get; set; }

    public string Name { get; set; }
    public string Category { get; set; }
    public string ArmorClassDisplay { get; set; }

    public bool GrantsStealthDisadvantage { get; set; }
    public int? StrengthScoreRequired { get; set; }

    public int? ArmorClassBase { get; set; }
    public bool ArmorClassAddsDexModifier { get; set; }
    public int? ArmorClassDexModifierCap { get; set; }

    public string DocumentName { get; set; }
    public string DocumentDisplayName { get; set; }
    public string DocumentKey { get; set; }
    public string DocumentPermalink { get; set; }

    public string PublisherName { get; set; }
    public string GameSystemName { get; set; }

    public string ExtraJson { get; set; }

    public Open5eArmor()
    {
        ExtraJson = "";
    }
}

public class Open5eArmorDisplayModel
{
    public string Title { get; set; }
    public string Subtitle { get; set; }

    public List<Open5eDisplayItem> SummaryItems { get; set; }

    public Open5eArmorDisplayModel()
    {
        SummaryItems = new List<Open5eDisplayItem>();
    }
}
