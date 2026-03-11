using System;
using System.Collections.Generic;

public class Open5eMagicItem
{
    public string Name { get; set; }
    public string Slug { get; set; }
    public string ItemType { get; set; }
    public string Description { get; set; }
    public string Rarity { get; set; }
    public string RequiresAttunement { get; set; }

    public string DocumentSlug { get; set; }
    public string DocumentTitle { get; set; }
    public string DocumentUrl { get; set; }

    public List<Open5eMagicItemSection> Sections { get; set; }
    public string ExtraJson { get; set; }

    public Open5eMagicItem()
    {
        Sections = new List<Open5eMagicItemSection>();
        ExtraJson = "";
    }
}

public class Open5eMagicItemSection
{
    public string Heading { get; set; }
    public string Body { get; set; }
    public List<string> BulletPoints { get; set; }

    public Open5eMagicItemSection()
    {
        BulletPoints = new List<string>();
    }
}

public class Open5eMagicItemDisplayModel
{
    public string Title { get; set; }
    public string Subtitle { get; set; }
    public List<Open5eDisplayItem> SummaryItems { get; set; }
    public List<Open5eMagicItemSection> Sections { get; set; }

    public Open5eMagicItemDisplayModel()
    {
        SummaryItems = new List<Open5eDisplayItem>();
        Sections = new List<Open5eMagicItemSection>();
    }
}
