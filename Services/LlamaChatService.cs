using System.Collections.Concurrent;
using LLama;
using LLama.Common;
using LLama.Sampling;
using LLama.Transformers;
using Microsoft.Extensions.Options;

public class LlamaChatService : IDisposable
{
    private readonly AiModelOptions _options;
    private readonly ILogger<LlamaChatService> _logger;
    private readonly string _sessionRoot;

    private readonly SemaphoreSlim _globalLock = new SemaphoreSlim(1, 1);

    private LLamaWeights _model;
    private SessionState _activeSession;
    private string _activeSessionId;

    public LlamaChatService(IOptions<AiModelOptions> options, ILogger<LlamaChatService> logger)
    {
        _options = options.Value;
        _logger = logger;
        _sessionRoot = Path.Combine(AppContext.BaseDirectory, "Sessions");
        Directory.CreateDirectory(_sessionRoot);
    }

    public Task InitializeAsync(CancellationToken cancellationToken)
    {
        if (_model != null)
            return Task.CompletedTask;

        if (string.IsNullOrWhiteSpace(_options.ModelPath))
            throw new InvalidOperationException("AiModel:ModelPath is not configured.");

        if (!File.Exists(_options.ModelPath))
            throw new FileNotFoundException("GGUF model not found.", _options.ModelPath);

        var modelParams = new ModelParams(_options.ModelPath)
        {
            ContextSize = _options.ContextSize,
            GpuLayerCount = _options.GpuLayerCount
        };

        _logger.LogInformation("Loading GGUF model from {Path}", _options.ModelPath);
        _model = LLamaWeights.LoadFromFile(modelParams);
        _logger.LogInformation("Model loaded.");
        return Task.CompletedTask;
    }

    public async Task<string> AskAsync(string sessionId, string userMessage, CancellationToken cancellationToken)
    {
        if (_model == null)
            throw new InvalidOperationException("Model is not initialized.");

        if (string.IsNullOrWhiteSpace(sessionId))
            sessionId = "default";

        await _globalLock.WaitAsync(cancellationToken);
        try
        {
            await EnsureSessionLoadedAsync(sessionId);

            TrimHistory(_activeSession.Session.History);

            var inferenceParams = new InferenceParams
            {
                SamplingPipeline = new DefaultSamplingPipeline
                {
                    Temperature = _options.Temperature
                },
                MaxTokens = _options.MaxTokens//,
               // AntiPrompts = new List<string> { "User:" }
            };

            var message = new ChatHistory.Message(AuthorRole.User, userMessage);
            var result = new System.Text.StringBuilder();

            await foreach (var text in _activeSession.Session.ChatAsync(message, inferenceParams, cancellationToken))
            {
                result.Append(text);
            }

            string finalText = result.ToString();

            int thinkStart = finalText.IndexOf("<think>", StringComparison.OrdinalIgnoreCase);
            if (thinkStart >= 0)
            {
                int thinkEnd = finalText.IndexOf("</think>", thinkStart, StringComparison.OrdinalIgnoreCase);
                if (thinkEnd >= 0)
                    finalText = finalText.Remove(thinkStart, (thinkEnd - thinkStart) + "</think>".Length);
                else
                    finalText = finalText.Substring(0, thinkStart);
            }

            finalText = finalText.Trim();
            /// 
            int cut = finalText.IndexOf("User:", StringComparison.OrdinalIgnoreCase);
            if (cut >= 0)
                finalText = finalText.Substring(0, cut).Trim();

            if (finalText.StartsWith("DM:", StringComparison.OrdinalIgnoreCase))
                finalText = finalText.Substring(3).Trim();
            await SaveActiveSessionAsync();
            return finalText;
        }
        finally
        {
            _globalLock.Release();
        }
    }

    private async Task EnsureSessionLoadedAsync(string sessionId)
    {
        if (_activeSession != null && string.Equals(_activeSessionId, sessionId, StringComparison.OrdinalIgnoreCase))
            return;

        await SaveActiveSessionAsync();
        DisposeActiveSession();

        _activeSession = CreateSession(sessionId);
        _activeSessionId = sessionId;

        var path = GetSessionPath(sessionId);
        if (Directory.Exists(path))
        {
            _activeSession.Session.LoadSession(path, true);
            _logger.LogInformation("Loaded session {SessionId}", sessionId);
        }
    }

    private SessionState CreateSession(string sessionId)
    {
        var modelParams = new ModelParams(_options.ModelPath)
        {
            ContextSize = _options.ContextSize,
            GpuLayerCount = _options.GpuLayerCount
        };

        var context = _model.CreateContext(modelParams);
        var executor = new InteractiveExecutor(context);

        var history = new ChatHistory();
        history.AddMessage(
            AuthorRole.System,
            "You are a Dungeon Master for D&D 5e. Reply with only the DM's next response. Never write for the user. Never output 'User:' 'Assistant:' or 'DM:'. Keep replies short."
        );

        var session = new ChatSession(executor, history);

        return new SessionState
        {
            Context = context,
            Session = session
        };
    }

    private void TrimHistory(ChatHistory history)
    {
        if (history.Messages.Count <= 12)
            return;

        var system = history.Messages.FirstOrDefault(m => m.AuthorRole == AuthorRole.System);
        var recent = history.Messages
            .Where(m => m.AuthorRole != AuthorRole.System)
            .Skip(Math.Max(0, history.Messages.Count - 11))
            .ToList();

        history.Messages.Clear();

        if (system != null)
            history.Messages.Add(system);

        foreach (var item in recent)
            history.Messages.Add(item);
    }

    private async Task SaveActiveSessionAsync()
    {
        if (_activeSession == null || string.IsNullOrWhiteSpace(_activeSessionId))
            return;

        var path = GetSessionPath(_activeSessionId);
        if (Directory.Exists(path))
            Directory.Delete(path, true);

        Directory.CreateDirectory(path);
        _activeSession.Session.SaveSession(path);
        await Task.CompletedTask;
    }

    private string GetSessionPath(string sessionId)
    {
        foreach (var c in Path.GetInvalidFileNameChars())
            sessionId = sessionId.Replace(c, '_');

        return Path.Combine(_sessionRoot, sessionId);
    }

    private void DisposeActiveSession()
    {
        if (_activeSession != null)
        {
            _activeSession.Dispose();
            _activeSession = null;
            _activeSessionId = null;
        }
    }

    public void Dispose()
    {
        try
        {
            SaveActiveSessionAsync().GetAwaiter().GetResult();
        }
        catch
        {
        }

        DisposeActiveSession();

        if (_model != null)
        {
            _model.Dispose();
            _model = null;
        }

        _globalLock.Dispose();
    }

    private sealed class SessionState : IDisposable
    {
        public LLamaContext Context { get; set; }
        public ChatSession Session { get; set; }

        public void Dispose()
        {
            if (Context != null)
                Context.Dispose();
        }
    }
}
