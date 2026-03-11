using System;
using System.Collections.Generic;

public class Open5eBackground
{
    public string Url { get; set; }
    public string Key { get; set; }
    public string Name { get; set; }
    public string Description { get; set; }

    public string DocumentName { get; set; }
    public string DocumentKey { get; set; }
    public string DocumentType { get; set; }
    public string DocumentDisplayName { get; set; }
    public string DocumentPermalink { get; set; }

    public string PublisherName { get; set; }
    public string PublisherKey { get; set; }
    public string PublisherUrl { get; set; }

    public string GameSystemName { get; set; }
    public string GameSystemKey { get; set; }
    public string GameSystemUrl { get; set; }

    public List<Open5eBackgroundBenefit> Benefits { get; set; }
    public string ExtraJson { get; set; }

    public Open5eBackground()
    {
        Benefits = new List<Open5eBackgroundBenefit>();
        ExtraJson = "";
    }
}

public class Open5eBackgroundBenefit
{
    public string Name { get; set; }
    public string Type { get; set; }
    public string RawDescription { get; set; }
    public List<Open5eBackgroundSection> Sections { get; set; }
    public List<Open5eBackgroundTable> Tables { get; set; }

    public Open5eBackgroundBenefit()
    {
        Sections = new List<Open5eBackgroundSection>();
        Tables = new List<Open5eBackgroundTable>();
    }
}

public class Open5eBackgroundSection
{
    public string Heading { get; set; }
    public string Body { get; set; }
    public List<string> BulletPoints { get; set; }

    public Open5eBackgroundSection()
    {
        BulletPoints = new List<string>();
    }
}

public class Open5eBackgroundTable
{
    public string Title { get; set; }
    public List<string> Headers { get; set; }
    public List<Open5eBackgroundTableRow> Rows { get; set; }

    public Open5eBackgroundTable()
    {
        Headers = new List<string>();
        Rows = new List<Open5eBackgroundTableRow>();
    }
}

public class Open5eBackgroundTableRow
{
    public List<string> Cells { get; set; }

    public Open5eBackgroundTableRow()
    {
        Cells = new List<string>();
    }
}

public class Open5eBackgroundDisplayModel
{
    public string Title { get; set; }
    public string Subtitle { get; set; }
    public List<Open5eDisplayItem> SummaryItems { get; set; }
    public List<Open5eBackgroundBenefit> Benefits { get; set; }

    public Open5eBackgroundDisplayModel()
    {
        SummaryItems = new List<Open5eDisplayItem>();
        Benefits = new List<Open5eBackgroundBenefit>();
    }
}
