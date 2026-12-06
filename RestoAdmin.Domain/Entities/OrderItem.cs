using RestoAdmin.Domain.Common;
using RestoAdmin.Domain.ValueObjects;
using RestoAdmin.Domain.Exceptions;

namespace RestoAdmin.Domain.Entities;

public class OrderItem : ITenantEntity
{
    public Guid TenantId { get; set; }
    public Guid OrderId { get; private set; }
    public Guid ProductId { get; private set; }
    public string ProductName { get; private set; }
    public int Quantity { get; private set; }
    public Money UnitPrice { get; private set; } // Precio congelado al momento del pedido

    private OrderItem() { }

    public OrderItem(Guid productId, string productName, int quantity, Money unitPrice)
    {
        if (productId == Guid.Empty) throw new DomainValidationException(nameof(productId), "El ID del producto es requerido.");
        if (string.IsNullOrWhiteSpace(productName)) throw new DomainValidationException(nameof(productName), "El nombre del producto es requerido.");
        if (quantity <= 0) throw new DomainValidationException(nameof(quantity), "La cantidad debe ser mayor a cero.");

        ProductName = productName.Trim();
        ProductId = productId;
        Quantity = quantity;

        //El precio es inmutable. Si se necesita actualizar, se debe crear un nuevo OrderItem o manejar en la capa de dominio superior.
        UnitPrice = unitPrice ?? throw new ArgumentNullException(nameof(unitPrice));
    }


    public Money CalculateSubtotal() => UnitPrice.Multiply(Quantity);


    /// <summary>
    /// La cantidad se puede cambiar mientras el pedido está en pending
    /// </summary>
    /// <param name="newQuantity"></param>
    /// <exception cref="DomainValidationException"></exception>
    internal void UpdateQuantity(int newQuantity)
    {
        if (newQuantity <= 0) 
            throw new DomainValidationException(nameof(newQuantity), "La cantidad debe ser mayor a cero.");
        Quantity = newQuantity;
    }

}
