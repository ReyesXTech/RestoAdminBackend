using System;
using Xunit;
using RestoAdmin.Domain.Entities;
using RestoAdmin.Domain.ValueObjects;

namespace RestoAdmin.UnitTests;

public class CustomerTests
{
    [Fact]
    public void CreateCustomer_Valid_Succeeds()
    {
        var addr = Address.Create("La Habana", "Plaza", "Calle 23 #123");
        var cust = new Customer("Client", PhoneNumber.Create("+5351234567"), addr);
        Assert.Equal("Client", cust.FullName);
    }

    [Fact]
    public void UpdateContact_ChangesPhoneAndAddress()
    {
        var addr = Address.Create("La Habana", "Plaza", "Calle 23 #123");
        var cust = new Customer("Client", PhoneNumber.Create("+5351234567"), addr);
        var newAddr = Address.Create("La Habana", "Plaza", "Calle 456 e/ A y B");
        cust.UpdateContact(PhoneNumber.Create("+5361234567"), newAddr);
        Assert.Equal(newAddr, cust.DefaultAddress);
        Assert.Equal("+5361234567", cust.Phone.Value);
    }
}