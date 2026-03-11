using Microsoft.AspNetCore.Mvc;

namespace AiDmLlamaSharp.Controllers;

[ApiController]
[Route("api/open5e")]
public sealed class Open5eController : ControllerBase
{
    private readonly Open5eCatalogService _catalogService;

    public Open5eController(Open5eCatalogService catalogService)
    {
        _catalogService = catalogService;
    }

    [HttpGet("status")]
    public async Task<ActionResult<Open5eStatus>> Status(CancellationToken cancellationToken)
    {
        Open5eStatus result = await _catalogService.GetStatusAsync(cancellationToken);
        return Ok(result);
    }

    [HttpPost("refresh")]
    public async Task<ActionResult<string>> Refresh(CancellationToken cancellationToken)
    {
        await _catalogService.InitializeAsync(cancellationToken);
        return Ok("Open5e import completed.");
    }

    [HttpGet("search")]
    public async Task<ActionResult<List<Open5eSearchResult>>> Search(
        [FromQuery] string type = "",
        [FromQuery] string name = "",
        [FromQuery] int? level = null,
        [FromQuery] string saveAbility = "",
        [FromQuery] int limit = 50,
        CancellationToken cancellationToken = default)
    {
        Open5eSearchRequest request = new Open5eSearchRequest
        {
            Type = type,
            Name = name,
            Level = level,
            SaveAbility = saveAbility,
            Limit = limit
        };

        List<Open5eSearchResult> result = await _catalogService.SearchAsync(request, cancellationToken);
        return Ok(result);
    }

    [HttpGet("classdetails")]
    public async Task<ActionResult<Open5eClassDisplayModel>> ClassDetails(
        [FromQuery] string name,
        CancellationToken cancellationToken = default)
    {
        Open5eSearchRequest request = new Open5eSearchRequest
        {
            Type = "classes",
            Name = name,
            Limit = 1
        };

        List<Open5eSearchResult> result = await _catalogService.SearchAsync(request, cancellationToken);

        if (result.Count == 0)
            return NotFound();

        Open5eClass parsed = Open5eClassParser.ParseFromRawJson(result[0].RawJson);
        Open5eClassDisplayModel display = Open5eClassParser.ToDisplayModel(parsed);
        return Ok(display);
    }
    [HttpGet("spellraw")]
    public async Task<ActionResult<string>> SpellRaw(
    [FromQuery] string name,
    CancellationToken cancellationToken = default)
    {
        Open5eSearchRequest request = new Open5eSearchRequest
        {
            Type = "spells",
            Name = name,
            Limit = 1
        };

        List<Open5eSearchResult> result =
            await _catalogService.SearchAsync(request, cancellationToken);

        if (result.Count == 0)
            return NotFound();

        return Ok(result[0].RawJson);
    }
    [HttpGet("spelldetails")]
    public async Task<ActionResult<Open5eSpellDisplayModel>> SpellDetails(
    [FromQuery] string name,
    CancellationToken cancellationToken = default)
    {
        Open5eSearchRequest request = new Open5eSearchRequest
        {
            Type = "spells",
            Name = name,
            Limit = 1
        };

        List<Open5eSearchResult> result = await _catalogService.SearchAsync(request, cancellationToken);

        if (result.Count == 0)
            return NotFound();

        Open5eSpell parsed = Open5eSpellParser.ParseFromRawJson(result[0].RawJson);
        Open5eSpellDisplayModel display = Open5eSpellParser.ToDisplayModel(parsed);
        return Ok(display);
    }
    [HttpGet("monsterdetails")]
    public async Task<ActionResult<Open5eMonsterDisplayModel>> MonsterDetails(
    [FromQuery] string name,
    CancellationToken cancellationToken = default)
    {
        Open5eSearchRequest request = new Open5eSearchRequest
        {
            Type = "monsters",
            Name = name,
            Limit = 1
        };

        List<Open5eSearchResult> result = await _catalogService.SearchAsync(request, cancellationToken);

        if (result.Count == 0)
            return NotFound();

        Open5eMonster parsed = Open5eMonsterParser.ParseFromRawJson(result[0].RawJson);
        Open5eMonsterDisplayModel display = Open5eMonsterParser.ToDisplayModel(parsed);
        return Ok(display);
    }

    [HttpGet("documentdetails")]
    public async Task<ActionResult<Open5eDocumentDisplayModel>> DocumentDetails(
        [FromQuery] string name,
        CancellationToken cancellationToken = default)
    {
        Open5eSearchRequest request = new Open5eSearchRequest
        {
            Type = "documents",
            Name = name,
            Limit = 1
        };

        List<Open5eSearchResult> result = await _catalogService.SearchAsync(request, cancellationToken);

        if (result.Count == 0)
            return NotFound();

        Open5eDocument parsed = Open5eDocumentParser.ParseFromRawJson(result[0].RawJson);
        Open5eDocumentDisplayModel display = Open5eDocumentParser.ToDisplayModel(parsed);
        return Ok(display);
    }
    [HttpGet("backgrounddetails")]
    public async Task<ActionResult<Open5eBackgroundDisplayModel>> BackgroundDetails(
        [FromQuery] string name,
        CancellationToken cancellationToken = default)
    {
        Open5eSearchRequest request = new Open5eSearchRequest
        {
            Type = "backgrounds",
            Name = name,
            Limit = 1
        };

        List<Open5eSearchResult> result = await _catalogService.SearchAsync(request, cancellationToken);

        if (result.Count == 0)
            return NotFound();

        Open5eBackground parsed = Open5eBackgroundParser.ParseFromRawJson(result[0].RawJson);
        Open5eBackgroundDisplayModel display = Open5eBackgroundParser.ToDisplayModel(parsed);
        return Ok(display);
    }
    [HttpGet("planedetails")]
    public async Task<ActionResult<Open5ePlaneDisplayModel>> PlaneDetails(
        [FromQuery] string name,
        CancellationToken cancellationToken = default)
    {
        Open5eSearchRequest request = new Open5eSearchRequest
        {
            Type = "planes",
            Name = name,
            Limit = 1
        };

        List<Open5eSearchResult> result = await _catalogService.SearchAsync(request, cancellationToken);

        if (result.Count == 0)
            return NotFound();

        Open5ePlane parsed = Open5ePlaneParser.ParseFromRawJson(result[0].RawJson);
        Open5ePlaneDisplayModel display = Open5ePlaneParser.ToDisplayModel(parsed);
        return Ok(display);
    }
    [HttpGet("featdetails")]
    public async Task<ActionResult<Open5eFeatDisplayModel>> FeatDetails(
        [FromQuery] string name,
        CancellationToken cancellationToken = default)
    {
        Open5eSearchRequest request = new Open5eSearchRequest
        {
            Type = "feats",
            Name = name,
            Limit = 1
        };

        List<Open5eSearchResult> result = await _catalogService.SearchAsync(request, cancellationToken);

        if (result.Count == 0)
            return NotFound();

        Open5eFeat parsed = Open5eFeatParser.ParseFromRawJson(result[0].RawJson);
        Open5eFeatDisplayModel display = Open5eFeatParser.ToDisplayModel(parsed);

        return Ok(display);
    }
    [HttpGet("conditiondetails")]
    public async Task<ActionResult<Open5eConditionDisplayModel>> ConditionDetails(
        [FromQuery] string name,
        CancellationToken cancellationToken = default)
    {
        Open5eSearchRequest request = new Open5eSearchRequest
        {
            Type = "conditions",
            Name = name,
            Limit = 1
        };

        List<Open5eSearchResult> result = await _catalogService.SearchAsync(request, cancellationToken);

        if (result.Count == 0)
            return NotFound();

        Open5eCondition parsed = Open5eConditionParser.ParseFromRawJson(result[0].RawJson);
        Open5eConditionDisplayModel display = Open5eConditionParser.ToDisplayModel(parsed);
        return Ok(display);
    }
    [HttpGet("racedetails")]
    public async Task<ActionResult<Open5eRaceDisplayModel>> RaceDetails(
        [FromQuery] string name,
        CancellationToken cancellationToken = default)
    {
        Open5eSearchRequest request = new Open5eSearchRequest
        {
            Type = "races",
            Name = name,
            Limit = 1
        };

        List<Open5eSearchResult> result = await _catalogService.SearchAsync(request, cancellationToken);

        if (result.Count == 0)
            return NotFound();

        Open5eRace parsed = Open5eRaceParser.ParseFromRawJson(result[0].RawJson);
        Open5eRaceDisplayModel display = Open5eRaceParser.ToDisplayModel(parsed);
        return Ok(display);
    }
    [HttpGet("magicitemdetails")]
    public async Task<ActionResult<Open5eMagicItemDisplayModel>> MagicItemDetails(
        [FromQuery] string name,
        CancellationToken cancellationToken = default)
    {
        Open5eSearchRequest request = new Open5eSearchRequest
        {
            Type = "magicitems",
            Name = name,
            Limit = 1
        };

        List<Open5eSearchResult> result = await _catalogService.SearchAsync(request, cancellationToken);

        if (result.Count == 0)
            return NotFound();

        Open5eMagicItem parsed = Open5eMagicItemParser.ParseFromRawJson(result[0].RawJson);
        Open5eMagicItemDisplayModel display = Open5eMagicItemParser.ToDisplayModel(parsed);
        return Ok(display);
    }
    [HttpGet("weapondetails")]
    public async Task<ActionResult<Open5eWeaponDisplayModel>> WeaponDetails(
        [FromQuery] string name,
        CancellationToken cancellationToken = default)
    {
        Open5eSearchRequest request = new Open5eSearchRequest
        {
            Type = "weapons",
            Name = name,
            Limit = 1
        };

        List<Open5eSearchResult> result = await _catalogService.SearchAsync(request, cancellationToken);

        if (result.Count == 0)
            return NotFound();

        Open5eWeapon parsed = Open5eWeaponParser.ParseFromRawJson(result[0].RawJson);
        Open5eWeaponDisplayModel display = Open5eWeaponParser.ToDisplayModel(parsed);
        return Ok(display);
    }
    [HttpGet("armordetails")]
    public async Task<ActionResult<Open5eArmorDisplayModel>> ArmorDetails(
        [FromQuery] string name,
        CancellationToken cancellationToken = default)
    {
        Open5eSearchRequest request = new Open5eSearchRequest
        {
            Type = "armor",
            Name = name,
            Limit = 1
        };

        List<Open5eSearchResult> result = await _catalogService.SearchAsync(request, cancellationToken);

        if (result.Count == 0)
            return NotFound();

        Open5eArmor parsed = Open5eArmorParser.ParseFromRawJson(result[0].RawJson);
        Open5eArmorDisplayModel display = Open5eArmorParser.ToDisplayModel(parsed);
        return Ok(display);
    }
    [HttpGet("sectiondetails")]
    public async Task<ActionResult<Open5eSectionDisplayModel>> SectionDetails(
        [FromQuery] string name,
        CancellationToken cancellationToken = default)
    {
        Open5eSearchRequest request = new Open5eSearchRequest
        {
            Type = "sections",
            Name = name,
            Limit = 1
        };

        List<Open5eSearchResult> result = await _catalogService.SearchAsync(request, cancellationToken);

        if (result.Count == 0)
            return NotFound();

        Open5eSection parsed = Open5eSectionParser.ParseFromRawJson(result[0].RawJson);
        Open5eSectionDisplayModel display = Open5eSectionParser.ToDisplayModel(parsed);
        return Ok(display);
    }

}

