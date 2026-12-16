using RestoAdmin.Application.Features.Auth;

namespace RestoAdmin.UnitTests;

public class PasswordPolicyTests
{
    private readonly ResetPasswordCommandValidator _resetValidator = new();
    private readonly AcceptInvitationCommandValidator _acceptValidator = new();

    [Theory]
    [InlineData("Admin123!")]
    [InlineData("Abcd1234")]
    [InlineData("unaClaveLarga123")]
    public void ResetPassword_AceptaMinimo8ConLetraYNumero(string password)
    {
        var result = _resetValidator.Validate(new ResetPasswordCommand("token", password));

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData("Ab12345")]   // 7 caracteres
    [InlineData("Abcdefgh")]  // sin número
    [InlineData("12345678")]  // sin letra
    [InlineData("")]          // vacía
    public void ResetPassword_RechazaClavesInvalidas(string password)
    {
        var result = _resetValidator.Validate(new ResetPasswordCommand("token", password));

        Assert.False(result.IsValid);
    }

    [Fact]
    public void ResetPassword_ExigeToken()
    {
        var result = _resetValidator.Validate(new ResetPasswordCommand("", "Admin123!"));

        Assert.False(result.IsValid);
    }

    [Theory]
    [InlineData("Admin123!", true)]
    [InlineData("Ab12345", false)]
    [InlineData("Abcdefgh", false)]
    public void AcceptInvitation_ValidaLaMismaPolitica(string password, bool expected)
    {
        var result = _acceptValidator.Validate(new AcceptInvitationCommand("token", password));

        Assert.Equal(expected, result.IsValid);
    }
}
