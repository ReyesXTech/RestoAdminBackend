namespace RestoAdmin.Domain.Entities;

public class TokenBlacklist
{
    public string Token { get; private set; }         // PK
    public DateTime ExpiresAtUtc { get; private set; }
    public DateTime RevokedAtUtc { get; private set; }

    private TokenBlacklist() { } // EF Core

    public TokenBlacklist(string token, DateTime expiresAtUtc)
    {
        Token = token;
        ExpiresAtUtc = expiresAtUtc;
        RevokedAtUtc = DateTime.UtcNow;
    }
}