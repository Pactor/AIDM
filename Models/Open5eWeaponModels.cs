using System;
using System.Collections.Generic;

public class Open5eWeapon
{
    public string Url { get; set; }
    public string Key { get; set; }

    public string Name { get; set; }
    public string DamageDice { get; set; }

    public string DamageTypeName { get; set; }
    public string DamageTypeKey { get; set; }
    public string DamageTypeUrl { get; set; }

    public string DistanceUnit { get; set; }
    public double? Range { get; set; }
    public double? LongRange { get; set; }

    public bool IsSimple { get; set; }
    public bool IsImprovised { get; set; }

    public string DocumentName { get; set; }
    public string DocumentDisplayName { get; set; }
    public string DocumentKey { get; set; }
    public string DocumentPermalink { get; set; }

    public string PublisherName { get; set; }
    public string GameSystemName { get; set; }

    public List<Open5eWeaponProperty> Properties { get; set; }

    public string ExtraJson { get; set; }

    public Open5eWeapon()
    {
        Properties = new List<Open5eWeaponProperty>();
        ExtraJson = "";
    }
}

public class Open5eWeaponProperty
{
    public string Name { get; set; }
    public string Type { get; set; }
    public string Url { get; set; }
    public string Description { get; set; }
    public string Detail { get; set; }
}

public class Open5eWeaponDisplayModel
{
    public string Title { get; set; }
    public string Subtitle { get; set; }

    public List<Open5eDisplayItem> SummaryItems { get; set; }
    public List<Open5eWeaponProperty> Properties { get; set; }

    public Open5eWeaponDisplayModel()
    {
        SummaryItems = new List<Open5eDisplayItem>();
        Properties = new List<Open5eWeaponProperty>();
    }
}
