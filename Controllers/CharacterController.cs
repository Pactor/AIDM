using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/character")]
[Authorize]
public sealed class CharacterController : ControllerBase
{
    private readonly CharacterService _characterService;

    public CharacterController(CharacterService characterService)
    {
        _characterService = characterService;
    }

    [HttpGet("races")]
    public async Task<ActionResult<List<RaceCarouselItem>>> GetRaces(CancellationToken cancellationToken)
    {
        List<RaceCarouselItem> races = await _characterService.GetRaceCarouselItemsAsync(cancellationToken);
        return Ok(races);
    }

    [HttpGet("status")]
    public async Task<ActionResult<object>> GetStatus(CancellationToken cancellationToken)
    {
        string username = User.Identity != null ? User.Identity.Name ?? "" : "";
        int count = await _characterService.GetCharacterCountForUserAsync(username, cancellationToken);
        bool underSoftCap = await _characterService.IsUnderSoftCapAsync(username, cancellationToken);

        return Ok(new
        {
            user = username,
            characterCount = count,
            softCap = 6,
            underSoftCap = underSoftCap
        });
    }
}
