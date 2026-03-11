using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/feats")]
public sealed class FeatController : ControllerBase
{
    private readonly FeatService _featService;

    public FeatController(FeatService featService)
    {
        _featService = featService;
    }

    [HttpGet("status")]
    public ActionResult<FeatIndexStatus> Status()
    {
        return Ok(_featService.GetStatus());
    }

    [HttpGet("search")]
    public ActionResult<List<FeatListItem>> Search(
        [FromQuery] string type = "",
        [FromQuery] string hasPrerequisite = "",
        [FromQuery] int? requiredLevelAtLeast = null,
        [FromQuery] string nameContains = "")
    {
        FeatFilter filter = new FeatFilter();
        filter.Type = type;
        filter.RequiredLevelAtLeast = requiredLevelAtLeast;
        filter.NameContains = nameContains;

        if (!string.IsNullOrWhiteSpace(hasPrerequisite))
        {
            if (string.Equals(hasPrerequisite, "true", StringComparison.OrdinalIgnoreCase))
                filter.HasPrerequisite = true;
            else if (string.Equals(hasPrerequisite, "false", StringComparison.OrdinalIgnoreCase))
                filter.HasPrerequisite = false;
        }

        return Ok(_featService.Search(filter));
    }

    [HttpGet("details")]
    public ActionResult<FeatInfo> Details([FromQuery] string slug = "")
    {
        FeatInfo feat = _featService.GetBySlug(slug);
        if (feat == null)
            return NotFound();

        return Ok(feat);
    }
}
