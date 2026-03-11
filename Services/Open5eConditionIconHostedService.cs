using Microsoft.Extensions.Options;

public sealed class Open5eConditionIconHostedService : IHostedService
{
    private readonly Open5eConditionIconSyncService _service;
    private readonly Open5eIconOptions _options;

    public Open5eConditionIconHostedService(
        Open5eConditionIconSyncService service,
        IOptions<Open5eIconOptions> options)
    {
        _service = service;
        _options = options.Value;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        if (_options.Enabled)
            await _service.SyncAsync(cancellationToken);
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }
}
