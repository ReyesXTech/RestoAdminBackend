using Xunit;
using RestoAdmin.Domain.Entities;
using RestoAdmin.Domain.ValueObjects;
using RestoAdmin.Domain.Enums;
using RestoAdmin.Domain.Exceptions;
using System;

namespace RestoAdmin.UnitTests;

public class UserTests
{
    [Fact]
    public void CreateUser_ValidProperties_Succeeds()
    {
        var phone = PhoneNumber.Create("+5351234567");
        var user = new User("John Doe", UserRole.Admin, "hash", phone);
        Assert.Equal("John Doe", user.FullName);
        Assert.Equal(UserRole.Admin, user.Role);
        Assert.True(user.CanManageUsers());
    }

    [Fact]
    public void CreateUser_NullName_Throws()
    {
        var phone = PhoneNumber.Create("+5351234567");
        Assert.Throws<ArgumentNullException>(() => new User(null!, UserRole.Operador, "hash", phone));
    }

    [Fact]
    public void UpdateProfile_ChangesNameAndPhone()
    {
        var phone = PhoneNumber.Create("+5351234567");
        var user = new User("John", UserRole.Operador, "hash", phone);
        var newPhone = PhoneNumber.Create("+5361234567");
        user.UpdateProfile("Jane", newPhone);
        Assert.Equal("Jane", user.FullName);
        Assert.Equal(newPhone, user.Phone);
    }

    [Fact]
    public void UpdatePassword_Empty_Throws()
    {
        var phone = PhoneNumber.Create("+5351234567");
        var user = new User("John", UserRole.Operador, "hash", phone);
        Assert.Throws<DomainValidationException>(() => user.UpdatePassword(string.Empty));
    }

    [Fact]
    public void CreateUser_WithEmail_NormalizesToLowercaseAndTrims()
    {
        var phone = PhoneNumber.Create("+5351234567");
        var user = new User("John", UserRole.Admin, "hash", phone, "  John@Example.COM ");

        Assert.Equal("john@example.com", user.Email);
    }

    [Fact]
    public void CreateUser_WithInvalidEmail_Throws()
    {
        var phone = PhoneNumber.Create("+5351234567");

        Assert.Throws<DomainValidationException>(() =>
            new User("John", UserRole.Admin, "hash", phone, "no-es-un-email"));
    }

    [Fact]
    public void UpdateEmail_Null_RemovesEmail()
    {
        var phone = PhoneNumber.Create("+5351234567");
        var user = new User("John", UserRole.Admin, "hash", phone, "john@example.com");

        user.UpdateEmail(null);

        Assert.Null(user.Email);
    }
}