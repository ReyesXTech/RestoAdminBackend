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
        var phone = PhoneNumber.Create("+12345678901");
        var user = new User("John Doe", UserRole.Admin, "hash", phone);
        Assert.Equal("John Doe", user.FullName);
        Assert.Equal(UserRole.Admin, user.Role);
        Assert.True(user.CanManageUsers());
    }

    [Fact]
    public void CreateUser_NullName_Throws()
    {
        var phone = PhoneNumber.Create("+12345678901");
        Assert.Throws<ArgumentNullException>(() => new User(null!, UserRole.Operator, "hash", phone));
    }

    [Fact]
    public void UpdateProfile_ChangesNameAndPhone()
    {
        var phone = PhoneNumber.Create("+12345678901");
        var user = new User("John", UserRole.Operator, "hash", phone);
        var newPhone = PhoneNumber.Create("+10987654321");
        user.UpdateProfile("Jane", newPhone);
        Assert.Equal("Jane", user.FullName);
        Assert.Equal(newPhone, user.Phone);
    }

    [Fact]
    public void UpdatePassword_Empty_Throws()
    {
        var phone = PhoneNumber.Create("+12345678901");
        var user = new User("John", UserRole.Operator, "hash", phone);
        Assert.Throws<DomainValidationException>(() => user.UpdatePassword(string.Empty));
    }
}
