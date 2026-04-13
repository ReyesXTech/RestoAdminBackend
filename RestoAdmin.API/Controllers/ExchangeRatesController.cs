using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RestoAdmin.Application.Features.ExchangeRate;

namespace RestoAdmin.API.Controllers;

[Authorize]
public class ExchangeRatesController : ApiControllerBase
{
    [HttpGet("current")]
    public async Task<ActionResult<ExchangeRateResponse>> GetToday()
    {
        var rate = await Mediator.Send(new GetTodayExchangeRateQuery());
        return Ok(rate);
    }

    [HttpPut("current")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpsertToday(UpsertTodayExchangeRateCommand command)
    {
        await Mediator.Send(command);
        return NoContent();
    }
}