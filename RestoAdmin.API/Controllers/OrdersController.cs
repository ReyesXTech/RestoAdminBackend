using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RestoAdmin.API.Attributes;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Common.Models;
using RestoAdmin.Application.Features.Order;
using RestoAdmin.Domain.Enums;

namespace RestoAdmin.API.Controllers;

[Authorize]
public class OrdersController : ApiControllerBase
{
    [HttpGet]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public async Task<ActionResult<PagedResult<OrderListItemDto>>> GetOrders(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        [FromQuery] string? searchTerm = null,
        [FromQuery] OrderStatus? status = null,
        [FromQuery] bool? onlyTodayPendingReady = null)
    {
        var query = new GetOrdersQuery(
            page,
            pageSize,
            fromDate,
            toDate,
            searchTerm,
            status,
            onlyTodayPendingReady
        );
        var result = await Mediator.Send(query);
        return Ok(result);
    }

    [HttpPost]
    public async Task<ActionResult<Guid>> Create(CreateOrderCommand command)
    {
        var orderId = await Mediator.Send(command);
        return CreatedAtAction(nameof(GetById), new { id = orderId }, orderId);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateOrder(Guid id, UpdateOrderCommand command)
    {
        if (id != command.OrderId)
            return BadRequest("El ID de la ruta no coincide con el del cuerpo.");

        await Mediator.Send(command);
        return NoContent();
    }

    [HttpGet("{id:guid}")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public async Task<ActionResult<OrderDetailResponse>> GetById(Guid id)
    {
        var order = await Mediator.Send(new GetOrderByIdQuery(id));
        return Ok(order);
    }

    [HttpPatch("{id:guid}/ready")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public async Task<IActionResult> MarkAsReady(Guid id)
    {
        await Mediator.Send(new UpdateOrderStatusCommand(id, OrderStatusAction.MarkAsReady));
        return NoContent();
    }

    [HttpPatch("{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid id, CancelOrderCommand command)
    {
        if (id != command.OrderId)
            return BadRequest("ID mismatch");

        await Mediator.Send(command);
        return NoContent();
    }

    [HttpPatch("{id:guid}/revert-to-pending")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public async Task<IActionResult> RevertToPending(Guid id)
    {
        await Mediator.Send(new RevertOrderToPendingCommand(id));
        return NoContent();
    }
}