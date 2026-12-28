using System.ComponentModel.DataAnnotations;

namespace Whisk_Bliss.Models;

public sealed class StaffPasswordResetToken
{
    public int Id { get; set; }

    public int StaffId { get; set; }

    // Store only a SHA-256 hash of the random, high-entropy token emailed to staff.
    [Required]
    [MaxLength(64)]
    public string TokenHash { get; set; } = string.Empty;

    public DateTime CreatedAtUtc { get; set; }

    public DateTime ExpiresAtUtc { get; set; }

    public DateTime? UsedAtUtc { get; set; }

    // SQL Server rowversion prevents two concurrent reset requests from consuming one token.
    [Timestamp]
    public byte[] RowVersion { get; set; } = [];

    public Staff? Staff { get; set; }
}
