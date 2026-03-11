using System;
using System.Collections.Generic;

public class Open5eFeat
{
    public string Url { get; set; }
    public string Key { get; set; }
    public string Name { get; set; }
    public string Description { get; set; }
    public string Prerequisite { get; set; }
    public string Type { get; set; }
    public bool HasPrerequisite { get; set; }

    public List<string> Benefits { get; set; }

    public string DocumentName { get; set; }
    public string DocumentDisplayName { get; set; }
    public string DocumentKey { get; set; }
    public string DocumentPermalink { get; set; }

    public string PublisherName { get; set; }
    public string GameSystemName { get; set; }

    public string ExtraJson { get; set; }

    public Open5eFeat()
    {
        Benefits = new List<string>();
        ExtraJson = "";
    }
}

public class Open5eFeatDisplayModel
{
    public string Title { get; set; }
    public string Subtitle { get; set; }

    public List<Open5eDisplayItem> SummaryItems { get; set; }
    public List<string> Benefits { get; set; }

    public Open5eFeatDisplayModel()
    {
        SummaryItems = new List<Open5eDisplayItem>();
        Benefits = new List<string>();
    }
}
