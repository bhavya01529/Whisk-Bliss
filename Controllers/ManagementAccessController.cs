using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Whisk_Bliss.Data;
using Whisk_Bliss.DTOs;
using Whisk_Bliss.Models;
using Whisk_Bliss.Services;

namespace Whisk_Bliss.Controllers;

[ApiController]
[Route("api/management/access")]
[Authorize(AuthenticationSchemes = JwtSchemes.Staff)]
public sealed class ManagementAccessController : ControllerBase
{
    private readonly MyDbContext _db;

    public ManagementAccessController(MyDbContext db)
    {
        _db = db;
    }

    [HttpGet("me")]
    [Authorize(Policy = AccessPolicies.ManagementDashboardView)]
    public async Task<ActionResult<ManagementAccessResponse>> GetCurrentAccess(
        CancellationToken cancellationToken)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var staffId))
            return Unauthorized();

        var staff = await _db.Staff
            .AsNoTracking()
            .Include(item => item.Roles)
                .ThenInclude(item => item.Role)
                    .ThenInclude(role => role.RolePermissions)
                        .ThenInclude(rolePermission => rolePermission.Permission)
            .SingleOrDefaultAsync(item => item.Id == staffId && item.IsActive, cancellationToken);

        if (staff is null)
            return Unauthorized();

        return Ok(new ManagementAccessResponse
        {
            StaffDatabaseId = staff.Id,
            StaffId = staff.StaffId,
            DisplayName = staff.DisplayName,
            Roles = staff.Roles.Select(item => item.Role.Name).Distinct().Order().ToList(),
            Permissions = staff.Roles
                .SelectMany(item => item.Role.RolePermissions)
                .Select(item => item.Permission.Name)
                .Distinct()
                .Order()
                .ToList()
        });
    }

    [HttpGet("roles")]
    [Authorize(Policy = AccessPolicies.RolesRead)]
    public async Task<ActionResult<List<RoleAccessResponse>>> GetRoles(
        CancellationToken cancellationToken)
    {
        var roles = await _db.AccessRoles
            .AsNoTracking()
            .Include(role => role.RolePermissions)
                .ThenInclude(rolePermission => rolePermission.Permission)
            .OrderBy(role => role.Id)
            .ToListAsync(cancellationToken);

        return Ok(roles.Select(role => new RoleAccessResponse
        {
            Name = role.Name,
            Description = role.Description,
            Permissions = role.RolePermissions
                .Select(item => item.Permission.Name)
                .Order()
                .ToList()
        }).ToList());
    }

    [HttpPut("staff/{staffId:int}/roles")]
    [Authorize(Policy = AccessPolicies.EmployeeRoleAssign)]
    public async Task<IActionResult> AssignStaffRoles(
        int staffId,
        [FromBody] AssignStaffRolesRequest request,
        CancellationToken cancellationToken)
    {
        var roleNames = request.RoleNames
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Select(AccessRoles.Normalize)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (roleNames.Count == 0)
            return BadRequest(new { message = "Assign at least one role." });

        var canAssignManagement = User.HasClaim(
            "permission", AccessPermissions.ManagementRoleAssign);
        if (roleNames.Any(AccessRoles.IsManagement) && !canAssignManagement)
            return Forbid();

        var staff = await _db.Staff
            .Include(item => item.Roles)
                .ThenInclude(item => item.Role)
            .SingleOrDefaultAsync(item => item.Id == staffId, cancellationToken);

        if (staff is null)
            return NotFound(new { message = "Staff account not found." });

        if (staff.Roles.Any(item => AccessRoles.IsManagement(item.Role.Name)) && !canAssignManagement)
            return Forbid();

        var roles = await _db.AccessRoles
            .Where(role => roleNames.Contains(role.Name))
            .ToListAsync(cancellationToken);
        if (roles.Count != roleNames.Count)
            return BadRequest(new { message = "One or more selected roles do not exist." });

        if (staff.Roles.Any(item => item.Role.Name == AccessRoles.Ceo) &&
            !roleNames.Contains(AccessRoles.Ceo, StringComparer.Ordinal) &&
            await _db.StaffRoles.CountAsync(
                item => item.Role.Name == AccessRoles.Ceo && item.Staff.IsActive,
                cancellationToken) <= 1)
        {
            return Conflict(new { message = "The last CEO role cannot be removed." });
        }

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        var requestedRoleIds = roles.Select(role => role.Id).ToHashSet();
        foreach (var currentRole in staff.Roles
                     .Where(item => !requestedRoleIds.Contains(item.RoleId))
                     .ToList())
        {
            staff.Roles.Remove(currentRole);
            _db.StaffRoles.Remove(currentRole);
        }

        var currentRoleIds = staff.Roles.Select(item => item.RoleId).ToHashSet();
        foreach (var role in roles.Where(item => !currentRoleIds.Contains(item.Id)))
        {
            var assignment = new StaffRole
            {
                StaffId = staff.Id,
                RoleId = role.Id,
                Role = role
            };
            staff.Roles.Add(assignment);
            _db.StaffRoles.Add(assignment);
        }
        staff.AuthorizationVersion++;
        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return NoContent();
    }
}
