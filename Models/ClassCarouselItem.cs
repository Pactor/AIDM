using System.Collections.Generic;

public sealed class ClassCarouselItem
{
    public string Name { get; set; }
    public string Slug { get; set; }
    public string ImageUrl { get; set; }
    public List<Open5eDisplayItem> SummaryItems { get; set; }
    public List<Open5eClassSection> DescriptionSections { get; set; }
    //public Open5eProgressionTable LevelProgression { get; set; }

    public ClassCarouselItem()
    {
        SummaryItems = new List<Open5eDisplayItem>();
        DescriptionSections = new List<Open5eClassSection>();
    }
}
