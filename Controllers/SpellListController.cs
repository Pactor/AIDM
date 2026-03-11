using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/spelllists")]
public sealed class SpellListController : ControllerBase
{
    private readonly SpellListService _spellListService;

    public SpellListController(SpellListService spellListService)
    {
        _spellListService = spellListService;
    }

    [HttpGet("status")]
    public ActionResult<SpellListStatus> Status()
    {
        return Ok(_spellListService.GetStatus());
    }

    [HttpGet("class")]
    public ActionResult<ClassSpellList> GetClass([FromQuery] string name = "")
    {
        ClassSpellList item = _spellListService.GetClassSpellList(name);
        if (item == null)
            return NotFound();

        return Ok(item);
    }

    [HttpGet("class/spells")]
    public ActionResult<List<SpellListItem>> GetClassSpells(
        [FromQuery] string name = "",
        [FromQuery] string level = "")
    {
        return Ok(_spellListService.GetSpellsForClass(name, level));
    }
}
