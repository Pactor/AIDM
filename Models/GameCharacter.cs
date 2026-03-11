public sealed class GameCharacter
{
    public int Id { get; set; }
    public string Username { get; set; }
    public string CharacterName { get; set; }
    public string RaceSlug { get; set; }
    public string RaceName { get; set; }
    public string ClassSlug { get; set; }
    public string ClassName { get; set; }
    public string StatsJson { get; set; }
    public string FeatsJson { get; set; }
    public string CreatedUtc { get; set; }
}
