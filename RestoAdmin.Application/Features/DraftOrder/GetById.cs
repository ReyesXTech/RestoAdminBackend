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
    private readonly IDateTimeProvider _dateTimeProvider;

    public GetDraftOrderByIdQueryHandler(
        IDraftOrderRepository draftOrderRepository,
        ICurrentExchangeRateRepository exchangeRateRepository,
         IDateTimeProvider dateTimeProvider)
    {
        _draftOrderRepository = draftOrderRepository;
        _exchangeRateRepository = exchangeRateRepository;
        _dateTimeProvider = dateTimeProvider;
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



        string city = string.IsNullOrWhiteSpace(draft.DeliveryAddress.City) ? "La Habana" : draft.DeliveryAddress.City;
        // Mapear dirección
        AddressDto? addressDto = null;
        if (draft.DeliveryAddress != null)
        {
            addressDto = new AddressDto(
                city,
                draft.DeliveryAddress.Municipality,
                draft.DeliveryAddress.Street,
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

        var desiredDeliveryLocal = draft.DesiredDeliveryAtUtc.HasValue
            ? _dateTimeProvider.ConvertToLocal(draft.DesiredDeliveryAtUtc.Value)
            : (DateTime?)null;

        return new DraftOrderResponse(
            draft.Id,
            draft.ClientName,
            draft.Phone?.ToDisplayString(),
            addressDto,
            desiredDeliveryLocal,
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
    DateTime? DesiredDeliveryTimeAtLocal,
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