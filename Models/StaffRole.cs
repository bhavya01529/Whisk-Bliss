namespace Whisk_Bliss.Models;

public sealed class StaffRole
{
    public int StaffId { get; set; }
    public int RoleId { get; set; }
    public Staff Staff { get; set; } = null!;
    public AccessRole Role { get; set; } = null!;
}
