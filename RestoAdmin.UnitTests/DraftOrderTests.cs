using System;
using Xunit;
using RestoAdmin.Domain.Entities;
using RestoAdmin.Domain.ValueObjects;
using RestoAdmin.Domain.Exceptions;
using RestoAdmin.Domain.Enums;

namespace RestoAdmin.UnitTests;

public class DraftOrderTests
{
    private readonly PhoneNumber _phone = PhoneNumber.Create("+5351234567");
    private readonly Address _address = Address.Create("Main", "City", "Municipality", "S1", null, "123");

    [Fact]
    public void CreateWithPhone_SetsPhoneAndId()
    {
        var draft = DraftOrder.CreateWithPhone(_phone);
        Assert.Equal(_phone, draft.Phone);
        Assert.NotEqual(Guid.Empty, draft.Id);
    }

    [Fact]
    public void SetClientName_UpdatesName()
    {
        var draft = DraftOrder.CreateWithPhone(_phone);
        draft.SetClientName("John Doe");
        Assert.Equal("John Doe", draft.ClientName);
    }

    [Fact]
    public void SetDeliveryAddress_UpdatesAddress()
    {
        var draft = DraftOrder.CreateWithPhone(_phone);
        draft.SetDeliveryAddress(_address);
        Assert.Equal(_address, draft.DeliveryAddress);
    }

    [Fact]
    public void AddItem_NewItem_IncreasesCount()
    {
        var draft = CreateCompleteDraft();
        Assert.Single(draft.Items);
    }

    [Fact]
    public void AddItem_DuplicateProduct_Throws()
    {
        var draft = CreateCompleteDraft();
        var productId = draft.Items.First().ProductId;
        Assert.Throws<DomainException>(() =>
            draft.AddItem(productId, "Product", 2, Money.Create(10, Currency.CUP)));
    }

    [Fact]
    public void UpdateItemQuantity_ExistingProduct_ChangesQuantity()
    {
        var draft = CreateCompleteDraft();
        var productId = draft.Items.First().ProductId;
        draft.UpdateItemQuantity(productId, 5);
        Assert.Equal(5, draft.Items.First().Quantity);
    }

    [Fact]
    public void RemoveItem_ExistingProduct_RemovesIt()
    {
        var draft = CreateCompleteDraft();
        var productId = draft.Items.First().ProductId;
        draft.RemoveItem(productId);
        Assert.Empty(draft.Items);
    }

    [Fact]
    public void MarkAsConfirmed_SetsConfirmedOrderId()
    {
        var draft = DraftOrder.CreateWithPhone(_phone);
        var orderId = Guid.NewGuid();
        draft.MarkAsConfirmed(orderId);
        Assert.Equal(orderId, draft.ConfirmedOrderId);
    }

    [Fact]
    public void MarkAsConfirmed_WhenAlreadyConfirmed_Throws()
    {
        var draft = DraftOrder.CreateWithPhone(_phone);
        draft.MarkAsConfirmed(Guid.NewGuid());
        Assert.Throws<DomainException>(() => draft.MarkAsConfirmed(Guid.NewGuid()));
    }

    [Fact]
    public void ResetConfirmation_ClearsConfirmedOrderId()
    {
        var draft = DraftOrder.CreateWithPhone(_phone);
        draft.MarkAsConfirmed(Guid.NewGuid());
        draft.ResetConfirmation();
        Assert.Null(draft.ConfirmedOrderId);
    }

    [Fact]
    public void IsComplete_WhenAllFieldsSet_ReturnsTrue()
    {
        var draft = CreateCompleteDraft();
        Assert.True(draft.IsComplete);
    }

    [Fact]
    public void IsComplete_MissingName_ReturnsFalse()
    {
        var draft = DraftOrder.CreateWithPhone(_phone);
        draft.SetDeliveryAddress(_address);
        draft.SetDesiredDeliveryTime(DateTime.UtcNow.AddHours(2));
        draft.AddItem(Guid.NewGuid(), "Product", 1, Money.Create(10, Currency.CUP));
        Assert.False(draft.IsComplete);
    }

    private DraftOrder CreateCompleteDraft()
    {
        var draft = DraftOrder.CreateWithPhone(_phone);
        draft.SetClientName("Client");
        draft.SetDeliveryAddress(_address);
        draft.SetDesiredDeliveryTime(DateTime.UtcNow.AddHours(2));
        draft.AddItem(Guid.NewGuid(), "Product", 1, Money.Create(10, Currency.CUP));
        return draft;
    }
}