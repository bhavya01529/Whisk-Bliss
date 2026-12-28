using System.ComponentModel.DataAnnotations;

namespace Whisk_Bliss.DTOs;

public sealed class CreateStaffRequest
{
    [Required]
    public string DisplayName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string PhoneNumber { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;

    // Omitted role assignment creates a least-privilege Order Staff account.
    public List<string> RoleNames { get; set; } = [];
}

public sealed class UpdateStaffRequest
{
    [Required]
    public string DisplayName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string PhoneNumber { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public string? Password { get; set; }

    // Null preserves existing role assignments; a supplied list replaces them.
    public List<string>? RoleNames { get; set; }
}

public sealed class StaffLoginRequest
{
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;
}

public sealed class StaffPasswordResetRequest
{
    [Required]
    [EmailAddress]
    [MaxLength(256)]
    public string Email { get; set; } = string.Empty;
}

public sealed class StaffPasswordResetConfirmRequest
{
    [Required]
    [EmailAddress]
    [MaxLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [StringLength(64, MinimumLength = 40)]
    public string Token { get; set; } = string.Empty;

    [Required]
    [StringLength(128, MinimumLength = 10)]
    public string NewPassword { get; set; } = string.Empty;
}

public sealed class StaffResponse
{
    public int Id { get; set; }
    public string StaffId { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public List<string> RoleNames { get; set; } = [];
}

public sealed class StaffAttendanceEntryResponse
{
    public string StaffId { get; set; } = string.Empty;
    public DateTimeOffset LoginTimeIndia { get; set; }
    public DateTimeOffset? LogoutTimeIndia { get; set; }
    public decimal WorkedHours { get; set; }
}

public sealed class StaffAttendanceResponse
{
    public string StaffId { get; set; } = string.Empty;
    public string TimeZone { get; set; } = "India Standard Time (IST, UTC+05:30)";
    public decimal TotalWorkedHours { get; set; }
    public List<StaffAttendanceEntryResponse> Records { get; set; } = new();
}


