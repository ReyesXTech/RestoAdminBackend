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
    public async Task<IActionResult> UpdateOrder(Guid id, [FromBody] UpdateOrderBody body)
    {
        var command = new UpdateOrderCommand(
            id,
            body.ClientName,
            body.Phone,
            body.DeliveryAddress,
            body.DesiredDeliveryTimeAtLocal,
            body.Items
        );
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
    public async Task<IActionResult> Cancel(Guid id, [FromBody] CancelOrderBody body)
    {
        var command = new CancelOrderCommand(id, body.Reason);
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

    [HttpPost("cancel-pending-from-today")]
    public async Task<IActionResult> CancelPendingFromToday()
    {
        await Mediator.Send(new CancelPendingOrdersFromTodayCommand());
        return Ok(new { message = "Pedidos pendientes de hoy cancelados." });
    }

    /// <summary>Nota interna del equipo (no la ve el cliente).</summary>
    [HttpPatch("{id:guid}/note")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public async Task<IActionResult> UpdateNote(Guid id, [FromBody] UpdateOrderNoteBody body)
    {
        await Mediator.Send(new UpdateOrderNoteCommand(id, body.Note));
        return NoContent();
    }

    public record UpdateOrderNoteBody(string? Note);
}