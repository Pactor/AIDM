public class LlamaStartupService : IHostedService
{
    private readonly LlamaChatService _chatService;

    public LlamaStartupService(LlamaChatService chatService)
    {
        _chatService = chatService;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await _chatService.InitializeAsync(cancellationToken);
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        _chatService.Dispose();
        return Task.CompletedTask;
    }
}
