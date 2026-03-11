using Microsoft.AspNetCore.Mvc;

namespace AiDmLlamaSharp.Controllers;

[ApiController]
[Route("api/chat")]
public class ChatController : ControllerBase
{
    private readonly LlamaChatService _chatService;

    public ChatController(LlamaChatService chatService)
    {
        _chatService = chatService;
    }

    [HttpPost]
    public async Task<ActionResult<ChatResponse>> Post([FromBody] ChatRequest request, CancellationToken cancellationToken)
    {
        if (request == null || string.IsNullOrWhiteSpace(request.Message))
            return BadRequest(new ChatResponse { Reply = "Message is required." });

        var sessionId = string.IsNullOrWhiteSpace(request.SessionId) ? "default" : request.SessionId;
        var reply = await _chatService.AskAsync(sessionId, request.Message, cancellationToken);

        return Ok(new ChatResponse { Reply = reply });
    }
}

public class ChatRequest
{
    public string SessionId { get; set; } = "";
    public string Message { get; set; } = "";
}

public class ChatResponse
{
    public string Reply { get; set; } = "";
}
