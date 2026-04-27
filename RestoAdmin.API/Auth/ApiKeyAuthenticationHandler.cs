using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using System.Security.Claims;
using System.Text.Encodings.Web;

namespace RestoAdmin.API.Auth;

public class ApiKeyAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SchemeName = "ApiKey";

    public ApiKeyAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder) : base(options, logger, encoder)
    {
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var configuration = Context.RequestServices.GetRequiredService<IConfiguration>();
        var configuredApiKey = configuration["ApiKey"];

        if (string.IsNullOrEmpty(configuredApiKey))
            return Task.FromResult(AuthenticateResult.Fail("API Key not configured."));

        if (!Request.Headers.TryGetValue("X-Api-Key", out var extractedApiKey))
            return Task.FromResult(AuthenticateResult.NoResult());

        if (!configuredApiKey.Equals(extractedApiKey))
            return Task.FromResult(AuthenticateResult.Fail("Invalid API Key."));

        var claims = new[]
        {
            new Claim(ClaimTypes.Name, "ApiAgent"),
            new Claim(ClaimTypes.Role, "ApiAgent"),
            new Claim("auth_type", "api_key")
        };
        var identity = new ClaimsIdentity(claims, SchemeName);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, SchemeName);

        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}