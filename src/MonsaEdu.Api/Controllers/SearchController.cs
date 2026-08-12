using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MonsaEdu.Application.Features.Search.Queries.GlobalSearch;

namespace MonsaEdu.Api.Controllers;

// بحث موحّد (مواد + مدرّسين) لشريط البحث في الهيدر - متاح لأي زائر حتى لو مش مسجّل دخول
[ApiController]
[Route("api/[controller]")]
[AllowAnonymous]
public class SearchController : ControllerBase
{
    private readonly ISender _mediator;

    public SearchController(ISender mediator) => _mediator = mediator;

    [HttpGet]
    public async Task<ActionResult<GlobalSearchResultDto>> Search([FromQuery] string q)
        => Ok(await _mediator.Send(new GlobalSearchQuery(q)));
}
