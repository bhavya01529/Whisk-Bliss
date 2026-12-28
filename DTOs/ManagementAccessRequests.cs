namespace Whisk_Bliss.DTOs;

public sealed class AssignStaffRolesRequest
{
    public List<string> RoleNames { get; set; } = [];
}

public sealed class RoleAccessResponse
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public List<string> Permissions { get; set; } = [];
}

public sealed class ManagementAccessResponse
{
    public int StaffDatabaseId { get; set; }
    public string StaffId { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public List<string> Roles { get; set; } = [];
    public List<string> Permissions { get; set; } = [];
}
