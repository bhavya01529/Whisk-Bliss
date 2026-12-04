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

    public ICollection<StaffAttendance> Attendances { get; set; } =
        new List<StaffAttendance>();
}

