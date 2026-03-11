using System.Collections.Generic;

public sealed class RaceCarouselItem
{
    public string Name { get; set; }
    public string Slug { get; set; }
    public string ImageUrl { get; set; }
    public List<Open5eDisplayItem> SummaryItems { get; set; }
    public List<Open5eKeyValue> SpeedItems { get; set; }
    public string Description { get; set; }
    public string Traits { get; set; }
    public List<SubraceItem> Subraces { get; set; } = new List<SubraceItem>();
    public RaceCarouselItem()
    {
        SummaryItems = new List<Open5eDisplayItem>();
        SpeedItems = new List<Open5eKeyValue>();
    }
}
public sealed class SubraceItem
{
    public string Name { get; set; }
    public string Description { get; set; }
}