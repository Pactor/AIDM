using System.Collections.Generic;

public sealed class FeatInfo
{
    public string Name { get; set; }
    public string Slug { get; set; }
    public string Type { get; set; }
    public bool HasPrerequisite { get; set; }
    public string PrerequisiteText { get; set; }
    public string Description { get; set; }
    public List<string> Benefits { get; set; }
    public int? RequiredLevel { get; set; }
    public List<FeatAbilityRequirement> RequiredAbilityScores { get; set; }
    public string RequiredFeatureText { get; set; }
    public string RequiredProficiencyText { get; set; }
    public string RawJson { get; set; }

    public FeatInfo()
    {
        Benefits = new List<string>();
        RequiredAbilityScores = new List<FeatAbilityRequirement>();
    }
}

public sealed class FeatAbilityRequirement
{
    public string Ability { get; set; }
    public int Score { get; set; }
}

public sealed class FeatFilter
{
    public string Type { get; set; }
    public bool? HasPrerequisite { get; set; }
    public int? RequiredLevelAtLeast { get; set; }
    public string NameContains { get; set; }
}

public sealed class FeatListItem
{
    public string Name { get; set; }
    public string Slug { get; set; }
    public string Type { get; set; }
    public bool HasPrerequisite { get; set; }
    public string PrerequisiteText { get; set; }
    public int? RequiredLevel { get; set; }
}

public sealed class FeatIndexStatus
{
    public int FeatCount { get; set; }
    public List<string> Types { get; set; }

    public FeatIndexStatus()
    {
        Types = new List<string>();
    }
}
