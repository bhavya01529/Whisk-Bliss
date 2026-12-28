namespace Whisk_Bliss.Models;

public sealed class AccessRole
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public ICollection<StaffRole> StaffRoles { get; set; } = new List<StaffRole>();
    public ICollection<RolePermission> RolePermissions { get; set; } = new List<RolePermission>();
}
