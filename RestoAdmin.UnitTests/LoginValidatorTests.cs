using RestoAdmin.Application.Features.Auth;

namespace RestoAdmin.UnitTests;

public class LoginValidatorTests
{
    private readonly LoginCommandValidator _validator = new();

    [Theory]
    [InlineData("rafa.ale.reyes.entretenimiento@gmail.com")]
    [InlineData("admin@restoadmin.local")]
    public void Login_AceptaComoIdentificadorUnEmail(string email)
    {
        var result = _validator.Validate(new LoginCommand(email, "Admin123!"));

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData("admin")]
    [InlineData("no-es-email")]
    [InlineData("")]
    public void Login_RechazaIdentificadoresQueNoSonEmail(string identifier)
    {
        var result = _validator.Validate(new LoginCommand(identifier, "Admin123!"));

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Login_ExigeContrasena()
    {
        var result = _validator.Validate(new LoginCommand("admin@restoadmin.local", ""));

        Assert.False(result.IsValid);
    }
}
