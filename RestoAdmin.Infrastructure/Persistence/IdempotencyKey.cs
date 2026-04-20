namespace RestoAdmin.Infrastructure.Persistence;

public class IdempotencyKey
{
    public string Key { get; set; } = null!;
    public string ResponseBody { get; set; } = null!;
    public int StatusCode { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
}