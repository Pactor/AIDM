using System;
using System.Collections.Generic;

public class Open5eSection
{
    public string Slug { get; set; }
    public string Name { get; set; }
    public string Description { get; set; }
    public string Parent { get; set; }

    public string DocumentSlug { get; set; }
    public string DocumentTitle { get; set; }
    public string DocumentLicenseUrl { get; set; }
    public string DocumentUrl { get; set; }

    public List<Open5eSectionContentBlock> Blocks { get; set; }
    public string ExtraJson { get; set; }

    public Open5eSection()
    {
        Blocks = new List<Open5eSectionContentBlock>();
        ExtraJson = "";
    }
}

public class Open5eSectionContentBlock
{
    public string Heading { get; set; }
    public string Body { get; set; }
    public List<string> BulletPoints { get; set; }
    public List<Open5eSectionTable> Tables { get; set; }

    public Open5eSectionContentBlock()
    {
        BulletPoints = new List<string>();
        Tables = new List<Open5eSectionTable>();
    }
}

public class Open5eSectionTable
{
    public string Title { get; set; }
    public List<string> Headers { get; set; }
    public List<Open5eSectionTableRow> Rows { get; set; }

    public Open5eSectionTable()
    {
        Headers = new List<string>();
        Rows = new List<Open5eSectionTableRow>();
    }
}

public class Open5eSectionTableRow
{
    public List<string> Cells { get; set; }

    public Open5eSectionTableRow()
    {
        Cells = new List<string>();
    }
}

public class Open5eSectionDisplayModel
{
    public string Title { get; set; }
    public string Subtitle { get; set; }
    public List<Open5eDisplayItem> SummaryItems { get; set; }
    public List<Open5eSectionContentBlock> Blocks { get; set; }

    public Open5eSectionDisplayModel()
    {
        SummaryItems = new List<Open5eDisplayItem>();
        Blocks = new List<Open5eSectionContentBlock>();
    }
}
