var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<AiModelOptions>(builder.Configuration.GetSection("AiModel"));
builder.Services.AddSingleton<LlamaChatService>();
builder.Services.AddHostedService<LlamaStartupService>();
builder.Services.Configure<Open5eOptions>(builder.Configuration.GetSection("Open5e"));
builder.Services.AddHttpClient<Open5eCatalogService>();
builder.Services.AddSingleton<Open5eCatalogService>();
builder.Services.AddHostedService<Open5eCatalogHostedService>();
builder.Services.Configure<Open5eIconOptions>(builder.Configuration.GetSection("Open5eIcons"));
builder.Services.AddHttpClient<Open5eConditionIconSyncService>();
builder.Services.AddSingleton<Open5eConditionIconSyncService>();
builder.Services.AddHostedService<Open5eConditionIconHostedService>();
builder.Services.AddSingleton<UserService>();
builder.Services.AddSingleton<CharacterService>();
builder.Services.AddSingleton<SpellService>();
builder.Services.AddSingleton<SpellListService>();
builder.Services.AddSingleton<FeatService>();
builder.Services.AddAuthentication("GameCookie")
.AddCookie("GameCookie", options =>
{
    options.LoginPath = "/index.html";
});

builder.Services.AddAuthorization();

builder.Services.AddControllers();

var app = builder.Build();
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
// initialize database
var scope = app.Services.CreateScope();
var users = scope.ServiceProvider.GetRequiredService<UserService>();
var characters = scope.ServiceProvider.GetRequiredService<CharacterService>();
var spellService = scope.ServiceProvider.GetRequiredService<SpellService>();
await spellService.InitializeAsync(CancellationToken.None);
var spellListService = scope.ServiceProvider.GetRequiredService<SpellListService>();
await spellListService.InitializeAsync(CancellationToken.None);
var featService = scope.ServiceProvider.GetRequiredService<FeatService>();
await featService.InitializeAsync(CancellationToken.None);
users.EnsureDatabase();
characters.EnsureDatabase();
characters.EnsureChoiceStateTable();
app.Run();