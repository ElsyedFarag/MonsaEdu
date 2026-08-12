using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MonsaEdu.Application.Features.Lookups.Queries.GetActiveAds;
using MonsaEdu.Application.Features.Lookups.Queries.GetCenters;
using MonsaEdu.Application.Features.Lookups.Queries.GetEnabledPaymentMethods;
using MonsaEdu.Application.Features.Lookups.Queries.GetGovernorates;
using MonsaEdu.Application.Features.Lookups.Queries.GetGrades;
using MonsaEdu.Application.Features.Lookups.Queries.GetSubjects;
using MonsaEdu.Application.Features.Lookups.Queries.GetSubscriptionPlans;

namespace MonsaEdu.Api.Controllers;

// بيانات مرجعية عامة (مراحل دراسية، مواد، محافظات، مراكز) - مطلوبة لملء القوائم المنسدلة في الواجهة
// (التسجيل، فلاتر المواد...) وميحتاجش صلاحيات خاصة
[ApiController]
[Route("api/[controller]")]
[AllowAnonymous]
public class LookupsController : ControllerBase
{
    private readonly ISender _mediator;

    public LookupsController(ISender mediator) => _mediator = mediator;

    [HttpGet("grades")]
    public async Task<ActionResult<List<GradeDto>>> GetGrades()
        => Ok(await _mediator.Send(new GetGradesQuery()));

    [HttpGet("subjects")]
    public async Task<ActionResult<List<SubjectDto>>> GetSubjects([FromQuery] int? gradeId)
        => Ok(await _mediator.Send(new GetSubjectsQuery(gradeId)));

    [HttpGet("governorates")]
    public async Task<ActionResult<List<GovernorateDto>>> GetGovernorates()
        => Ok(await _mediator.Send(new GetGovernoratesQuery()));

    [HttpGet("centers")]
    public async Task<ActionResult<List<CenterDto>>> GetCenters([FromQuery] int governorateId)
        => Ok(await _mediator.Send(new GetCentersQuery(governorateId)));

    [HttpGet("subscription-plans")]
    public async Task<ActionResult<List<SubscriptionPlanDto>>> GetSubscriptionPlans()
        => Ok(await _mediator.Send(new GetSubscriptionPlansQuery()));

    [HttpGet("ads")]
    public async Task<ActionResult<List<ActiveAdDto>>> GetActiveAds()
        => Ok(await _mediator.Send(new GetActiveAdsQuery()));

    [HttpGet("payment-methods")]
    public async Task<ActionResult<List<EnabledPaymentMethodDto>>> GetEnabledPaymentMethods()
        => Ok(await _mediator.Send(new GetEnabledPaymentMethodsQuery()));
}
