using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RestoAdmin.Application.Features.Analytics;

namespace RestoAdmin.API.Controllers;

[Authorize]
public class AnalyticsController : ApiControllerBase
{
    [HttpGet("summary")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public async Task<ActionResult<AnalyticsSummaryResponse>> Summary([FromQuery] int days = 7)
    {
        var summary = await Mediator.Send(new GetAnalyticsSummaryQuery(days));
        return Ok(summary);
    }
}
