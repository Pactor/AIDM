using System;
using System.Collections.Generic;

public class Open5ePlane
{
    public string Slug { get; set; }
    public string Name { get; set; }
    public string Description { get; set; }
    public string Parent { get; set; }
    public string DocumentSlug { get; set; }
    public string DocumentTitle { get; set; }
    public string DocumentUrl { get; set; }
    public string ExtraJson { get; set; }

    public Open5ePlane()
    {
        ExtraJson = "";
    }
}

public class Open5ePlaneDisplayModel
{
    public string Title { get; set; }
    public string Subtitle { get; set; }
    public List<Open5eDisplayItem> SummaryItems { get; set; }
    public string Description { get; set; }

    public Open5ePlaneDisplayModel()
    {
        SummaryItems = new List<Open5eDisplayItem>();
    }
}
