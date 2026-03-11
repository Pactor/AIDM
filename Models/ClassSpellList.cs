using System.Collections.Generic;

public sealed class ClassSpellList
{
    public string ClassName { get; set; }
    public string Slug { get; set; }
    public List<string> SpellSlugs { get; set; }
    public string DocumentTitle { get; set; }

    public ClassSpellList()
    {
        SpellSlugs = new List<string>();
    }
}

public sealed class SpellListStatus
{
    public List<string> Classes { get; set; }

    public SpellListStatus()
    {
        Classes = new List<string>();
    }
}
