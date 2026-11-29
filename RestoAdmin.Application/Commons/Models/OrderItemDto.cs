using RestoAdmin.Domain.Enums;

namespace RestoAdmin.Application.Common.Models;

public record OrderItemDto(
    Guid ProductId,
    string ProductName,
    int Quantity,
    decimal UnitPriceAmount,
    Currency UnitPriceCurrency,
    decimal SubtotalAmount,
    Currency SubtotalCurrency
);