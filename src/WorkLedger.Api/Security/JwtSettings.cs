namespace WorkLedger.Api.Security;

public sealed class JwtSettings
{
    public string SigningKey { get; set; } = string.Empty;
    public string Issuer { get; set; } = "WorkLedger";
    public string Audience { get; set; } = "WorkLedger.Client";
    public int AccessTokenMinutes { get; set; } = 60;
}
