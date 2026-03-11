using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/character-flow")]
[Authorize]
public sealed class CharacterFlowController : ControllerBase
{
    private readonly CharacterService _characterService;

    public CharacterFlowController(CharacterService characterService)
    {
        _characterService = characterService;
    }

    [HttpGet("state")]
    public async Task<ActionResult<CharacterChoiceState>> GetState(CancellationToken cancellationToken)
    {
        string username = User.Identity != null ? User.Identity.Name ?? "" : "";
        CharacterChoiceState state = await _characterService.GetChoiceStateAsync(username, cancellationToken);
        return Ok(state);
    }

    [HttpPost("select-race")]
    public async Task<ActionResult<object>> SelectRace([FromBody] SelectRaceRequest request, CancellationToken cancellationToken)
    {
        string username = User.Identity != null ? User.Identity.Name ?? "" : "";
        await _characterService.SaveRaceChoiceAsync(username, request.RaceSlug, request.RaceName, cancellationToken);
        return Ok(new { ok = true });
    }

    [HttpGet("classes")]
    public async Task<ActionResult<List<ClassCarouselItem>>> GetClasses(CancellationToken cancellationToken)
    {
        List<ClassCarouselItem> classes = await _characterService.GetClassCarouselItemsAsync(cancellationToken);
        return Ok(classes);
    }
    [HttpPost("select-class")] 
    public async Task<ActionResult<object>> SelectClass([FromBody] SelectClassRequest request, CancellationToken cancellationToken) 
    { 
        string username = User.Identity != null ? User.Identity.Name ?? "" : ""; 
        await _characterService.SaveClassChoiceAsync(username, request.ClassSlug, request.ClassName, cancellationToken); 
        return Ok(new { ok = true }); 
    }
    public sealed class SelectClassRequest { public string ClassSlug { get; set; } public string ClassName { get; set; } }
}

public sealed class SelectRaceRequest
{
    public string RaceSlug { get; set; }
    public string RaceName { get; set; }
}
