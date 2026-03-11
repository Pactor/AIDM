public sealed class Open5eIconOptions
{
    public bool Enabled { get; set; } = true;
    public string LocalRoot { get; set; } = "wwwroot\\icons\\conditions";
    public string PublicBasePath { get; set; } = "/icons/conditions/";
    public bool ForceRefresh { get; set; } = false;
}
