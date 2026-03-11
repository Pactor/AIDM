using Microsoft.Extensions.Options;

public sealed class Open5eCatalogHostedService : IHostedService
{
    private readonly Open5eCatalogService _service;
    private readonly Open5eOptions _options;

    public Open5eCatalogHostedService(Open5eCatalogService service, IOptions<Open5eOptions> options)
    {
        _service = service;
        _options = options.Value;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        if (_options.ImportOnStartup)
        {
            await _service.InitializeAsync(cancellationToken);
        }
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }
}
