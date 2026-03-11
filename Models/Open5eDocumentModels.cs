using System;
using System.Collections.Generic;

public class Open5eDocument
{
    public string Url { get; set; }
    public string Key { get; set; }
    public string DisplayName { get; set; }
    public string Name { get; set; }
    public string Description { get; set; }
    public string Type { get; set; }
    public string Author { get; set; }
    public string PublicationDate { get; set; }
    public string Permalink { get; set; }
    public string DistanceUnit { get; set; }
    public string WeightUnit { get; set; }

    public string PublisherName { get; set; }
    public string PublisherKey { get; set; }
    public string PublisherUrl { get; set; }

    public string GameSystemName { get; set; }
    public string GameSystemKey { get; set; }
    public string GameSystemUrl { get; set; }

    public List<Open5eLinkItem> Licenses { get; set; }

    public string ExtraJson { get; set; }

    public Open5eDocument()
    {
        Licenses = new List<Open5eLinkItem>();
        ExtraJson = "";
    }
}

public class Open5eLinkItem
{
    public string Name { get; set; }
    public string Key { get; set; }
    public string Url { get; set; }
}

public class Open5eDocumentDisplayModel
{
    public string Title { get; set; }
    public string Subtitle { get; set; }
    public List<Open5eDisplayItem> SummaryItems { get; set; }
    public List<Open5eDisplayItem> PublisherItems { get; set; }
    public List<Open5eDisplayItem> SystemItems { get; set; }
    public List<Open5eLinkItem> Licenses { get; set; }

    public Open5eDocumentDisplayModel()
    {
        SummaryItems = new List<Open5eDisplayItem>();
        PublisherItems = new List<Open5eDisplayItem>();
        SystemItems = new List<Open5eDisplayItem>();
        Licenses = new List<Open5eLinkItem>();
    }
}
