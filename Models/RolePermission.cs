namespace Whisk_Bliss.Models;

public sealed class RolePermission
{
    public int RoleId { get; set; }
    public int PermissionId { get; set; }
    public AccessRole Role { get; set; } = null!;
    public AccessPermission Permission { get; set; } = null!;
}
