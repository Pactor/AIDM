public class Open5eOptions
{
    public string DatabasePath { get; set; } = "Data\\open5e.db";
    public string ApiRoot { get; set; } = "https://api.open5e.com/";
    public int PageSize { get; set; } = 100;
    public bool ForceRefreshOnStartup { get; set; } = false;
    public bool ImportOnStartup { get; set; } = true;
}
