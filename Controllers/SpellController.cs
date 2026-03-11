using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/spells")]
public sealed class SpellController : ControllerBase
{
    private readonly SpellService _spellService;

    public SpellController(SpellService spellService)
    {
        _spellService = spellService;
    }

    [HttpGet("status")]
    public ActionResult<SpellIndexStatus> Status()
    {
        return Ok(_spellService.GetStatus());
    }

    [HttpGet("search")]
    public ActionResult<List<SpellListItem>> Search(
        [FromQuery] string className = "",
        [FromQuery] int? level = null,
        [FromQuery] string school = "",
        [FromQuery] string targetType = "")
    {
        SpellFilter filter = new SpellFilter();
        filter.ClassName = className;
        filter.Level = level;
        filter.School = school;
        filter.TargetType = targetType;

        return Ok(_spellService.Search(filter));
    }

    [HttpGet("details")]
    public ActionResult<SpellInfo> Details([FromQuery] string slug = "")
    {
        SpellInfo spell = _spellService.GetBySlug(slug);
        if (spell == null)
            return NotFound();

        return Ok(spell);
    }
}
