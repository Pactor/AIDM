using System;
using System.Collections.Generic;

public class Open5eCondition
{
    public string Url { get; set; }
    public string Key { get; set; }
    public string Name { get; set; }

    public string DocumentName { get; set; }
    public string DocumentKey { get; set; }
    public string DocumentType { get; set; }
    public string DocumentDisplayName { get; set; }
    public string DocumentPermalink { get; set; }

    public string PublisherName { get; set; }
    public string GameSystemName { get; set; }

    public string IconName { get; set; }
    public string IconKey { get; set; }
    public string IconUrl { get; set; }
    public string IconFileUrl { get; set; }
    public string IconAltText { get; set; }
    public string IconAttribution { get; set; }

    public List<Open5eConditionDescription> Descriptions { get; set; }

    public string ExtraJson { get; set; }

    public Open5eCondition()
    {
        Descriptions = new List<Open5eConditionDescription>();
        ExtraJson = "";
    }
}

public class Open5eConditionDescription
{
    public string Description { get; set; }
    public string Document { get; set; }
    public string GameSystem { get; set; }
}

public class Open5eConditionDisplayModel
{
    public string Title { get; set; }
    public string Subtitle { get; set; }

    public List<Open5eDisplayItem> SummaryItems { get; set; }
    public List<Open5eDisplayItem> IconItems { get; set; }
    public List<Open5eConditionDescription> Descriptions { get; set; }

    public Open5eConditionDisplayModel()
    {
        SummaryItems = new List<Open5eDisplayItem>();
        IconItems = new List<Open5eDisplayItem>();
        Descriptions = new List<Open5eConditionDescription>();
    }
}
