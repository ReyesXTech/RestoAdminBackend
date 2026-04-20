using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RestoAdmin.API.Attributes;
using RestoAdmin.Application.Features.DraftOrder;

namespace RestoAdmin.API.Controllers;

[ApiController]
[Route("api/draft-orders")]
[ApiKey]       // Usar este atributo personalizado para autenticación por API Key (agente IA)
public class DraftOrdersController : ApiControllerBase
{
    [HttpPost]
    public async Task<ActionResult<Guid>> Create(CreateDraftOrderCommand command)
    {
        var draftId = await Mediator.Send(command);
        return Ok(draftId);
    }

    [HttpPut("{id:guid}/client-name")]
    public async Task<IActionResult> SetClientName(Guid id, SetDraftOrderClientNameCommand command)
    {
        if (id != command.DraftOrderId) return BadRequest("ID mismatch");
        await Mediator.Send(command);
        return NoContent();
    }


    [HttpPost("{id:guid}/confirm")]
    [RateLimit(5, 60)]
    [Idempotent]
    public async Task<ActionResult<Guid>> Confirm(Guid id)
    {
        var orderId = await Mediator.Send(new ConfirmDraftOrderCommand(id));
        return Ok(orderId);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<DraftOrderResponse>> GetById(Guid id)
    {
        var draft = await Mediator.Send(new GetDraftOrderByIdQuery(id));
        return Ok(draft);
    }


    [HttpPut("{id:guid}/address")]
    public async Task<IActionResult> SetAddress(Guid id, SetDraftOrderAddressCommand command)
    {
        if (id != command.DraftOrderId)
            return BadRequest("ID mismatch");
        await Mediator.Send(command);
        return NoContent();
    }

    [HttpPut("{id:guid}/delivery-time")]
    public async Task<IActionResult> SetDeliveryTime(Guid id, SetDraftOrderDeliveryTimeCommand command)
    {
        if (id != command.DraftOrderId)
            return BadRequest("ID mismatch");
        await Mediator.Send(command);
        return NoContent();
    }

    [HttpPost("{id:guid}/items")]
    public async Task<IActionResult> AddItem(Guid id, AddDraftOrderItemCommand command)
    {
        if (id != command.DraftOrderId)
            return BadRequest("ID mismatch");
        await Mediator.Send(command);
        return NoContent();
    }

    [HttpPut("{id:guid}/items/{productId:guid}")]
    public async Task<IActionResult> UpdateItemQuantity(Guid id, Guid productId, UpdateDraftOrderItemQuantityCommand command)
    {
        if (id != command.DraftOrderId || productId != command.ProductId)
            return BadRequest("ID mismatch");
        await Mediator.Send(command);
        return NoContent();
    }

    [HttpDelete("{id:guid}/items/{productId:guid}")]
    public async Task<IActionResult> RemoveItem(Guid id, Guid productId)
    {
        await Mediator.Send(new RemoveDraftOrderItemCommand(id, productId));
        return NoContent();
    }

    [HttpPut("{id:guid}/update-preferences")]
    public async Task<IActionResult> SetUpdatePreferences(Guid id, SetDraftOrderUpdatePreferencesCommand command)
    {
        if (id != command.DraftOrderId)
            return BadRequest("ID mismatch");
        await Mediator.Send(command);
        return NoContent();
    }

}