using System;
using System.Collections.Generic;
using Xunit;
using RestoAdmin.Domain.Entities;
using RestoAdmin.Domain.ValueObjects;
using RestoAdmin.Domain.Exceptions;

namespace RestoAdmin.UnitTests;

public class CustomerTests
{
    // ---------- CreateCustomer (Tabla 3.1) ----------

    [Fact]
    public void CreateCustomer_Valid_Succeeds()
    {
        var addr = Address.Create("La Habana", "Plaza", "Calle 23 #123");
        var phone = PhoneNumber.Create("+5351234567");
        var cust = new Customer("Client", phone, addr);

        Assert.Equal("Client", cust.FullName);
        Assert.Equal(phone, cust.Phone);
        Assert.Equal(addr, cust.DefaultAddress);
    }

    [Fact]
    public void CreateCustomer_WithNullName_ThrowsException()
    {
        Assert.Throws<ArgumentNullException>(
            () =>
            new Customer(null!, PhoneNumber.Create("+5351234567"),
                  Address.Create("La Habana", "Plaza", "Calle 23 #123")));
    }

    [Fact]
    public void CreateCustomer_WithEmptyName_ThrowsException()
    {
        Assert.Throws<DomainValidationException>(() =>
            new Customer("", PhoneNumber.Create("+5351234567"),
                 Address.Create("La Habana", "Plaza", "Calle 23 #123")));
    }

    [Fact]
    public void CreateCustomer_WithNullPhone_ThrowsException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new Customer("Client", null!, 
                   Address.Create("La Habana", "Plaza", "Calle 23 #123")));
    }

    // ---------- UpdateCustomer (Tabla 3.2) ----------

    [Fact]
    public void UpdateContact_Valid_ChangesNameAndAddress()
    {
        var cust = new Customer("Client",
            PhoneNumber.Create("+5351234567"),
            Address.Create("La Habana", "Plaza", "Calle 23 #123"));
        var newAddr = Address.Create("La Habana", "Plaza", "Calle 456 e/ A y B");

        cust.UpdateContact("Updated Client", newAddr);

        Assert.Equal("Updated Client", cust.FullName);
        Assert.Equal(newAddr, cust.DefaultAddress);
        Assert.Equal("+5351234567", cust.Phone.Value); // Teléfono no cambia
    }

    [Fact]
    public void UpdateContact_WithNullName_ThrowsArgumentNullException()
    {
        var cust = new Customer("Client",
            PhoneNumber.Create("+5351234567"),
            Address.Create("La Habana", "Plaza", "Calle 23 #123"));

        Assert.Throws<ArgumentNullException>(
            () => cust.UpdateContact(null!, Address
                    .Create("La Habana", "Plaza", "Calle 456")));
    }

    [Fact]
    public void UpdateContact_WithNullAddress_ThrowsArgumentNullException()
    {
        var cust = new Customer("Client",
            PhoneNumber.Create("+5351234567"),
            Address.Create("La Habana", "Plaza", "Calle 23 #123"));

        Assert.Throws<ArgumentNullException>(
            () => cust.UpdateContact("New Name", null!));
    }
}