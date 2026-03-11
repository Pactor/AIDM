using System;
using System.Collections.Generic;

public class Open5eRace
{
    public string Name { get; set; }
    public string Slug { get; set; }
    public string Description { get; set; }

    public string AbilityScoreIncreaseText { get; set; }
    public List<Open5eRaceAsi> AbilityScoreIncreases { get; set; }

    public string Age { get; set; }
    public string Alignment { get; set; }
    public string Size { get; set; }
    public string SizeRaw { get; set; }

    public List<Open5eKeyValue> Speed { get; set; }
    public string SpeedText { get; set; }

    public string Languages { get; set; }
    public string Vision { get; set; }
    public string Traits { get; set; }

    public List<Open5eRaceSubrace> Subraces { get; set; }

    public string DocumentSlug { get; set; }
    public string DocumentTitle { get; set; }
    public string DocumentUrl { get; set; }

    public string ExtraJson { get; set; }

    public Open5eRace()
    {
        AbilityScoreIncreases = new List<Open5eRaceAsi>();
        Speed = new List<Open5eKeyValue>();
        Subraces = new List<Open5eRaceSubrace>();
        ExtraJson = "";
    }
}

public class Open5eRaceAsi
{
    public List<string> Attributes { get; set; }
    public int? Value { get; set; }

    public Open5eRaceAsi()
    {
        Attributes = new List<string>();
    }
}

public class Open5eRaceSubrace
{
    public string Name { get; set; }
    public string Slug { get; set; }
    public string Description { get; set; }

    public string AbilityScoreIncreaseText { get; set; }
    public List<Open5eRaceAsi> AbilityScoreIncreases { get; set; }
    public string Traits { get; set; }

    public string DocumentSlug { get; set; }
    public string DocumentTitle { get; set; }
    public string DocumentUrl { get; set; }

    public Open5eRaceSubrace()
    {
        AbilityScoreIncreases = new List<Open5eRaceAsi>();
    }
}

public class Open5eRaceDisplayModel
{
    public string Title { get; set; }
    public string Subtitle { get; set; }

    public List<Open5eDisplayItem> SummaryItems { get; set; }
    public List<Open5eKeyValue> SpeedItems { get; set; }
    public List<Open5eRaceSubrace> Subraces { get; set; }

    public string Description { get; set; }
    public string Traits { get; set; }

    public Open5eRaceDisplayModel()
    {
        SummaryItems = new List<Open5eDisplayItem>();
        SpeedItems = new List<Open5eKeyValue>();
        Subraces = new List<Open5eRaceSubrace>();
    }
}
