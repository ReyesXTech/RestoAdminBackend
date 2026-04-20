using MediatR;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Common.Exceptions;
using RestoAdmin.Application.Common.Models;
using RestoAdmin.Domain.Enums;

namespace RestoAdmin.Application.Features.DraftOrder;

public record GetDraftOrderByIdQuery(Guid Id) : IRequest<DraftOrderResponse>;

public class GetDraftOrderByIdQueryHandler : IRequestHandler<GetDraftOrderByIdQuery, DraftOrderResponse>
{
    private readonly IDraftOrderRepository _draftOrderRepository;
    private readonly ICurrentExchangeRateRepository _exchangeRateRepository;

    public GetDraftOrderByIdQueryHandler(
        IDraftOrderRepository draftOrderRepository,
        ICurrentExchangeRateRepository exchangeRateRepository)
    {
        _draftOrderRepository = draftOrderRepository;
        _exchangeRateRepository = exchangeRateRepository;
    }

    public async Task<DraftOrderResponse> Handle(GetDraftOrderByIdQuery request, CancellationToken cancellationToken)
    {
        var draft = await _draftOrderRepository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Domain.Entities.DraftOrder), request.Id);

        // Obtener tasas de cambio actuales
        var exchangeRates = await _exchangeRateRepository.GetCurrentAsync(cancellationToken);
        var rates = exchangeRates.Rates;

        // Calcular total en CUP sumando subtotales de ítems
        decimal totalCup = draft.Items.Sum(i => i.UnitPrice.Amount * i.Quantity);

        // Convertir a USD y EUR usando las tasas (evitar división por cero)
        decimal totalUsd = rates.UsdToCup > 0 ? totalCup / rates.UsdToCup : 0;
        decimal totalEur = rates.EurToCup > 0 ? totalCup / rates.EurToCup : 0;

        // Mapear dirección
        AddressDto? addressDto = null;
        if (draft.DeliveryAddress != null)
        {
            addressDto = new AddressDto(
                draft.DeliveryAddress.City,
                draft.DeliveryAddress.Municipality,
                draft.DeliveryAddress.MainStreet,
                draft.DeliveryAddress.Street1,
                draft.DeliveryAddress.Street2,
                draft.DeliveryAddress.HouseNumber,
                draft.DeliveryAddress.ApartmentNumber,
                draft.DeliveryAddress.AdditionalInfo
            );
        }

        // Mapear ítems
        var itemDtos = draft.Items.Select(i =>
        {

            var subtotal = i.CalculateSubtotal();
            return new DraftOrderItemDto(
            i.ProductId,
            i.ProductName,
            i.Quantity,
            i.UnitPrice.Amount,
            i.UnitPrice.Currency.ToString(),
              subtotal.Amount,
              subtotal.Currency
            );
        }).ToList();

        return new DraftOrderResponse(
            draft.Id,
            draft.ClientName,
            draft.Phone?.Value,
            addressDto,
            draft.DesiredDeliveryTimeUtc,
            itemDtos,
            draft.UpdateCustomerName,
            draft.UpdateCustomerAddress,
            draft.IsComplete,
            totalCup,
            totalUsd,
            totalEur
        );
    }
}

// DTOs de respuesta
public record DraftOrderResponse(
    Guid Id,
    string? ClientName,
    string? Phone,
    AddressDto? DeliveryAddress,
    DateTime? DesiredDeliveryTimeUtc,
    List<DraftOrderItemDto> Items,
    bool UpdateCustomerName,
    bool UpdateCustomerAddress,
    bool IsComplete,
    decimal EstimatedTotalCup,
    decimal EstimatedTotalUsd,
    decimal EstimatedTotalEur
);




public record DraftOrderItemDto(
    Guid ProductId,
    string ProductName,
    int Quantity,
    decimal UnitPriceAmount,
    string UnitPriceCurrency,
    decimal SubtotalAmount,   
    Currency SubtotalCurrency 
);