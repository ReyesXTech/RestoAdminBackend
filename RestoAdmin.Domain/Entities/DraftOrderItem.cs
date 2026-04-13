using RestoAdmin.Domain.ValueObjects;
using RestoAdmin.Domain.Exceptions;

namespace RestoAdmin.Domain.Entities;

public class DraftOrderItem
{
    public Guid ProductId { get; private set; }
    public string ProductName { get; private set; }
    public int Quantity { get; private set; }
    public Money UnitPrice { get; private set; }

    // ✅ Constructor privado sin parámetros para EF Core
    private DraftOrderItem() { }

    internal DraftOrderItem(Guid productId, string productName, int quantity, Money unitPrice)
    {
        ProductId = productId;
        ProductName = productName;
        Quantity = quantity;
        UnitPrice = unitPrice;
    }

    internal void UpdateQuantity(int newQuantity)
    {
        if (newQuantity <= 0) throw new DomainException("La cantidad debe ser mayor a cero.");
        Quantity = newQuantity;
    }

    public Money CalculateSubtotal() => UnitPrice.Multiply(Quantity);
}