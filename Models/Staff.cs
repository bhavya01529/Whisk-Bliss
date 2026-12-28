using System.ComponentModel.DataAnnotations;

namespace Whisk_Bliss.Models;

public class Staff
{
    public int Id { get; set; }

    [Required]
    [MaxLength(12)]
    public string StaffId { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string DisplayName { get; set; } = string.Empty;

    [Required]
    [MaxLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [MaxLength(30)]
    public string PhoneNumber { get; set; } = string.Empty;

    [Required]
    public string PasswordHash { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    // Incrementing this invalidates previously issued staff JWTs after role changes.
    public int AuthorizationVersion { get; set; } = 1;

    public ICollection<StaffAttendance> Attendances { get; set; } =
        new List<StaffAttendance>();

    public ICollection<StaffRole> Roles { get; set; } = new List<StaffRole>();
}

