using RestoAdmin.Domain.Entities;
using RestoAdmin.Domain.Enums;
using RestoAdmin.Domain.Exceptions;
using RestoAdmin.Domain.ValueObjects;
using System;
using Xunit;

namespace RestoAdmin.UnitTests;

public class OrderTests
{
    private readonly Guid _customerId = Guid.NewGuid();
    private readonly Address _address = Address.Create("La Habana", "Plaza", "Calle 23 #123 e/ L y M");
    private readonly PhoneNumber _phone = PhoneNumber.Create("+5351234567");

    [Fact]
    public void CreateOrder_Valid_SetsProperties()
    {
        var createdAt = DateTime.UtcNow;
        var desiredTime = DateTime.UtcNow.AddHours(1);
        var order = new Order(_customerId, "Client", _phone, _address, desiredTime, createdAt);
        Assert.Equal(_customerId, order.CustomerId);
        Assert.Equal("Client", order.ClientName);
        Assert.Equal(OrderStatus.Pendiente, order.Status);
        Assert.Equal(createdAt, order.CreationAtUtc);
        Assert.Equal(desiredTime, order.DesiredDeliveryAtUtc);
    }


    [Fact]
	public void AddItem_RecalculateTotal()
	{
		var order = CreateOrder();
		var item = new OrderItem(Guid.NewGuid(), "P", 2, Money.Create(5, Currency.CUP));
		order.AddItem(item);
		Assert.Single(order.Items);
		Assert.Equal(10m, order.Total.Amount);
	}

	[Fact]
	public void AddItem_WhenNotPending_Throws()
	{
		var order = CreateOrder();
		order.MarkAsReady(DateTime.UtcNow);
		Assert.Throws<DomainException>(() => order.AddItem(new OrderItem(Guid.NewGuid(), "P", 1, Money.Create(1))));
	}

	[Fact]
	public void UpdateItemQuantity_Works()
	{
		var order = CreateOrder();
		var productId = Guid.NewGuid();
		var item = new OrderItem(productId, "P", 2, Money.Create(5, Currency.CUP));
		order.AddItem(item);

		order.UpdateItemQuantity(productId, 5);
		Assert.Equal(5, order.Items.First().Quantity);
		Assert.Equal(25m, order.Total.Amount);
	}

	[Fact]
	public void Cancel_Order_SetsStatusCancelledAndReason()
	{
		var order = CreateOrder();
		var canceledAt = DateTime.UtcNow;
		order.Cancel("Cliente pidió cancelar", canceledAt);
		Assert.Equal(OrderStatus.Cancelado, order.Status);
		Assert.Equal("Cliente pidió cancelar", order.CancelReason);
		Assert.Equal(canceledAt, order.CanceledAtUtc);
	}

	[Fact]
	public void Cancel_WithoutReason_UsesDefault()
	{
		var order = CreateOrder();
		var canceledAt = DateTime.UtcNow;
		order.Cancel(null, canceledAt);
		Assert.Equal("Cancelado por el usuario", order.CancelReason);
		Assert.Equal(canceledAt, order.CanceledAtUtc);
	}

	[Fact]
	public void Cancel_WhenAlreadyCancelled_Throws()
	{
		var order = CreateOrder();
		order.Cancel(null, DateTime.UtcNow);
		Assert.Throws<DomainException>(() => order.Cancel(null, DateTime.UtcNow));
	}

	[Fact]
	public void Cancel_WhenReady_Throws()
	{
		var order = CreateOrder();
		order.MarkAsReady(DateTime.UtcNow);
		Assert.Throws<DomainException>(() => order.Cancel(null, DateTime.UtcNow));
	}

	[Fact]
	public void MarkAsReady_FromPending_ChangesStatus()
	{
		var order = CreateOrder();
		var readyAt = DateTime.UtcNow;
		order.MarkAsReady(readyAt);
		Assert.Equal(OrderStatus.Listo, order.Status);
		Assert.Equal(readyAt, order.ReadyAtUtc);
	}

	[Fact]
	public void MarkAsReady_WhenAlreadyReady_DoesNothing()
	{
		var order = CreateOrder();
		var readyAt = DateTime.UtcNow;
		order.MarkAsReady(readyAt);
		var firstReadyTime = order.ReadyAtUtc;
		order.MarkAsReady(DateTime.UtcNow.AddMinutes(5));
		Assert.Equal(OrderStatus.Listo, order.Status);
		Assert.Equal(firstReadyTime, order.ReadyAtUtc);
	}

	[Fact]
	public void MarkAsReady_WhenCancelled_Throws()
	{
		var order = CreateOrder();
		order.Cancel(null, DateTime.UtcNow);
		Assert.Throws<DomainException>(() => order.MarkAsReady(DateTime.UtcNow));
	}

	[Fact]
	public void RevertToPending_FromReady_Works()
	{
		var order = CreateOrder();
		order.MarkAsReady(DateTime.UtcNow);
		order.RevertToPending();
		Assert.Equal(OrderStatus.Pendiente, order.Status);
		Assert.Null(order.ReadyAtUtc);
	}

	[Fact]
	public void RevertToPending_FromCancelled_Works()
	{
		var order = CreateOrder();
		order.Cancel(null, DateTime.UtcNow);
		order.RevertToPending();
		Assert.Equal(OrderStatus.Pendiente, order.Status);
		Assert.Null(order.CanceledAtUtc);
		Assert.Null(order.CancelReason);
	}

	[Fact]
	public void RevertToPending_WhenAlreadyPending_Throws()
	{
		var order = CreateOrder();
		Assert.Throws<DomainException>(() => order.RevertToPending());
	}

	[Fact]
	public void UpdateFromDraft_WhenNotPending_Throws()
	{
		var order = CreateOrder();
		order.MarkAsReady(DateTime.UtcNow);
		var draft = CreateValidDraft();
		Assert.Throws<DomainException>(() => order.UpdateFromDraft(draft));
	}

    [Fact]
    public void UpdateFromDraft_UpdatesAllFields()
    {
        var order = CreateOrder();
        var oldProductId = Guid.NewGuid();
        order.AddItem(new OrderItem(oldProductId, "Old Product", 1, Money.Create(5, Currency.CUP)));

        var draft = DraftOrder.CreateWithPhone(_phone);
        draft.SetClientName("New Client");
        draft.SetDeliveryAddress(Address.Create("La Habana", "Plaza", "Calle 456 e/ A y B"));
        draft.SetDesiredDeliveryTime(DateTime.UtcNow.AddHours(3));

        var newProductId = Guid.NewGuid();
        draft.AddItem(newProductId, "New Product", 3, Money.Create(10, Currency.CUP));

        order.UpdateFromDraft(draft);

        Assert.Equal("New Client", order.ClientName);
        Assert.Equal("La Habana", order.DeliveryAddress.City);
        Assert.Equal("Calle 456 e/ A y B", order.DeliveryAddress.Street);
        Assert.Single(order.Items);
        var item = order.Items.First();
        Assert.Equal(newProductId, item.ProductId);
        Assert.Equal("New Product", item.ProductName);
        Assert.Equal(3, item.Quantity);
        Assert.Equal(30m, order.Total.Amount);
    }

    private Order CreateOrder() =>
        new(_customerId, "Client", _phone, _address, DateTime.UtcNow.AddHours(1), DateTime.UtcNow);

    private DraftOrder CreateValidDraft()
    {
        var draft = DraftOrder.CreateWithPhone(_phone);
        draft.SetClientName("Client");
        draft.SetDeliveryAddress(_address);
        draft.SetDesiredDeliveryTime(DateTime.UtcNow.AddHours(2));
        draft.AddItem(Guid.NewGuid(), "Product", 1, Money.Create(10, Currency.CUP));
        return draft;
    }
}