namespace Whisk_Bliss.Models;

public sealed class RevokedToken
{
    // JWT ID (jti). The token itself is never stored.
    public string TokenId { get; set; } = string.Empty;
    public DateTime ExpiresAtUtc { get; set; }
}
