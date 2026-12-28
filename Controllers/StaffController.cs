using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Whisk_Bliss.Data;
using Whisk_Bliss.DTOs;
using Whisk_Bliss.Models;
using Whisk_Bliss.Services;

namespace Whisk_Bliss.Controllers;

[ApiController]
[Route("api/staff")]
[Authorize(AuthenticationSchemes = JwtSchemes.Staff)]
public class StaffController : ControllerBase
{
    private static readonly TimeZoneInfo IndiaTimeZone =
        TimeZoneInfo.FindSystemTimeZoneById(
            OperatingSystem.IsWindows() ? "India Standard Time" : "Asia/Kolkata");
    private readonly MyDbContext _db;
    private readonly IPasswordHasher<Staff> _passwordHasher;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly IEmailOtpSender _emailSender;
    private readonly ILogger<StaffController> _logger;

    public StaffController(
        MyDbContext db,
        IPasswordHasher<Staff> passwordHasher,
        IJwtTokenService jwtTokenService,
        IEmailOtpSender emailSender,
        ILogger<StaffController> logger)
    {
        _db = db;
        _passwordHasher = passwordHasher;
        _jwtTokenService = jwtTokenService;
        _emailSender = emailSender;
        _logger = logger;
    }

    // Staff accounts can only be created by a CEO or HR account with the
    // staff.create.employee permission. Management-role assignment is checked below.
    [Authorize(Policy = AccessPolicies.StaffCreateEmployee)]
    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreateStaffRequest request,
        CancellationToken cancellationToken)
    {
        var email = NormalizeEmail(request.Email);

        var requestedRoleNames = NormalizeRoleNames(request.RoleNames);
        if (requestedRoleNames.Count == 0)
            requestedRoleNames.Add(AccessRoles.OrderStaff);

        var requestedRoles = await FindRolesAsync(requestedRoleNames, cancellationToken);
        if (requestedRoles is null)
            return BadRequest(new { message = "One or more selected roles do not exist." });

        if (requestedRoleNames.Any(AccessRoles.IsManagement) &&
            !HasPermission(AccessPermissions.StaffCreateManagement))
        {
            return Forbid();
        }

        if (await _db.Staff.AnyAsync(staff => staff.Email == email, cancellationToken))
        {
            return Conflict(new { message = "This email is already created." });
        }

        var staff = new Staff
        {
            DisplayName = request.DisplayName.Trim(),
            Email = email,
            PhoneNumber = request.PhoneNumber.Trim(),
            IsActive = true
        };

        staff.PasswordHash = _passwordHasher.HashPassword(staff, request.Password);
        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        _db.Staff.Add(staff);

        try
        {
            await _db.SaveChangesAsync(cancellationToken);

            // Id is a non-reused SQL identity; formatting it creates WB01, WB02, ...
            staff.StaffId = $"WB{staff.Id:00}";
            foreach (var role in requestedRoles)
            {
                staff.Roles.Add(new StaffRole { StaffId = staff.Id, RoleId = role.Id, Role = role });
            }
            await _db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is SqlException sqlException &&
                  (sqlException.Number == 2601 || sqlException.Number == 2627))
        {
            return Conflict(new { message = "This email or staff ID is already in use." });
        }

        return CreatedAtAction(
            nameof(GetById),
            new { id = staff.Id },
            ToResponse(staff));
    }

    // POST api/staff/password-reset/request. The response is identical whether
    // or not an active account uses the submitted email address.
    [AllowAnonymous]
    [EnableRateLimiting("StaffPasswordResetRequest")]
    [HttpPost("password-reset/request")]
    public async Task<IActionResult> RequestPasswordReset(
        [FromBody] StaffPasswordResetRequest request,
        CancellationToken cancellationToken)
    {
        const string safeMessage =
            "If an active staff account uses that email, a password reset token will be sent.";
        var email = NormalizeEmail(request.Email);
        var staff = await _db.Staff.SingleOrDefaultAsync(
            item => item.Email == email && item.IsActive,
            cancellationToken);

        if (staff is null)
            return Accepted(new { message = safeMessage });

        var now = DateTime.UtcNow;
        var previousTokens = await _db.StaffPasswordResetTokens
            .Where(item => item.StaffId == staff.Id && item.UsedAtUtc == null)
            .ToListAsync(cancellationToken);
        foreach (var previousToken in previousTokens)
            previousToken.UsedAtUtc = now;

        var token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
        _db.StaffPasswordResetTokens.Add(new StaffPasswordResetToken
        {
            StaffId = staff.Id,
            TokenHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token))),
            CreatedAtUtc = now,
            ExpiresAtUtc = now.AddMinutes(15)
        });
        await _db.SaveChangesAsync(cancellationToken);

        try
        {
            await _emailSender.SendPasswordResetTokenAsync(
                staff.Email,
                token,
                cancellationToken);
        }
        catch (Exception exception)
        {
            // Keep the public response non-enumerating and make the unsent token unusable.
            _logger.LogError(exception, "Could not send a staff password reset email.");
            var unsentTokenHash = Convert.ToHexString(
                SHA256.HashData(Encoding.UTF8.GetBytes(token)));
            var unsentToken = await _db.StaffPasswordResetTokens.SingleOrDefaultAsync(
                item => item.TokenHash == unsentTokenHash,
                CancellationToken.None);
            if (unsentToken is not null)
            {
                unsentToken.UsedAtUtc = DateTime.UtcNow;
                await _db.SaveChangesAsync(CancellationToken.None);
            }
        }

        return Accepted(new { message = safeMessage });
    }

    // POST api/staff/password-reset/confirm. The token is single-use, expires
    // after 15 minutes, and is never stored in plaintext.
    [AllowAnonymous]
    [EnableRateLimiting("StaffPasswordResetConfirm")]
    [HttpPost("password-reset/confirm")]
    public async Task<IActionResult> ConfirmPasswordReset(
        [FromBody] StaffPasswordResetConfirmRequest request,
        CancellationToken cancellationToken)
    {
        var email = NormalizeEmail(request.Email);
        var tokenHash = Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(request.Token)));
        var now = DateTime.UtcNow;

        var resetToken = await _db.StaffPasswordResetTokens
            .Include(item => item.Staff)
            .SingleOrDefaultAsync(
                item => item.TokenHash == tokenHash &&
                        item.Staff != null &&
                        item.Staff.Email == email &&
                        item.Staff.IsActive &&
                        item.UsedAtUtc == null &&
                        item.ExpiresAtUtc > now,
                cancellationToken);

        if (resetToken?.Staff is null)
            return BadRequest(new { message = "The reset token is invalid, expired, or already used." });

        resetToken.UsedAtUtc = now;
        resetToken.Staff.PasswordHash = _passwordHasher.HashPassword(
            resetToken.Staff,
            request.NewPassword);
        resetToken.Staff.AuthorizationVersion++;

        try
        {
            // EF saves both changes atomically. RowVersion prevents concurrent reuse.
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return BadRequest(new { message = "The reset token is invalid, expired, or already used." });
        }

        return Ok(new { message = "Password updated. You can now sign in with the new password." });
    }

    // POST api/staff/login: starts an attendance session on successful login.
    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<IActionResult> Login(
        [FromBody] StaffLoginRequest request,
        CancellationToken cancellationToken)
    {
        var email = NormalizeEmail(request.Email);
        var staff = await _db.Staff.SingleOrDefaultAsync(
            item => item.Email == email,
            cancellationToken);

        if (staff is null || !staff.IsActive)
        {
            return Unauthorized(new { message = "Invalid email or password." });
        }

        var result = _passwordHasher.VerifyHashedPassword(
            staff,
            staff.PasswordHash,
            request.Password);

        if (result == PasswordVerificationResult.Failed)
        {
            return Unauthorized(new { message = "Invalid email or password." });
        }

        if (result == PasswordVerificationResult.SuccessRehashNeeded)
        {
            staff.PasswordHash = _passwordHasher.HashPassword(staff, request.Password);
        }

        var openAttendance = await _db.StaffAttendances.AnyAsync(
            item => item.StaffRecordId == staff.Id &&
                    item.LogoutTimeIndia == null,
            cancellationToken);

        if (!openAttendance)
        {
            _db.StaffAttendances.Add(new StaffAttendance
            {
                StaffRecordId = staff.Id,
                LoginTimeIndia = IndiaNow()
            });
        }

        await _db.SaveChangesAsync(cancellationToken);

        var assignments = await _db.StaffRoles
            .AsNoTracking()
            .Where(item => item.StaffId == staff.Id)
            .Select(item => new
            {
                RoleName = item.Role.Name,
                PermissionNames = item.Role.RolePermissions
                    .Select(rolePermission => rolePermission.Permission.Name)
            })
            .ToListAsync(cancellationToken);

        var roleNames = assignments.Select(item => item.RoleName).Distinct().ToArray();
        var permissionNames = assignments
            .SelectMany(item => item.PermissionNames)
            .Distinct()
            .ToArray();
        var token = _jwtTokenService.CreateStaffToken(staff, roleNames, permissionNames);
        return Ok(new
        {
            accessToken = token.AccessToken,
            tokenType = token.TokenType,
            expiresAtUtc = token.ExpiresAtUtc,
            roles = roleNames,
            permissions = permissionNames,
            staff = ToResponse(staff, roleNames)
        });
    }

    // POST api/staff/logout: closes this staff member's open attendance record.
    [HttpPost("logout")]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        await RevokeCurrentTokenAsync(cancellationToken);
        var staffId = CurrentStaffDatabaseId();

        if (staffId is not null)
        {
            var attendance = await _db.StaffAttendances
                .Where(item => item.StaffRecordId == staffId.Value &&
                               item.LogoutTimeIndia == null)
                .OrderByDescending(item => item.LoginTimeIndia)
                .FirstOrDefaultAsync(cancellationToken);

            if (attendance is not null)
            {
                attendance.LogoutTimeIndia = IndiaNow();
                await _db.SaveChangesAsync(cancellationToken);
            }
        }


        return NoContent();
    }

    // GET api/staff/attendance/me: this staff member's own attendance only.
    [HttpGet("attendance/me")]
    public async Task<IActionResult> GetMyAttendance(CancellationToken cancellationToken)
    {
        var staffDatabaseId = CurrentStaffDatabaseId();

        if (staffDatabaseId is null)
        {
            return Unauthorized();
        }

        var staff = await _db.Staff
            .AsNoTracking()
            .SingleOrDefaultAsync(
                item => item.Id == staffDatabaseId.Value,
                cancellationToken);

        if (staff is null)
        {
            return Unauthorized();
        }

        var records = await _db.StaffAttendances
            .AsNoTracking()
            .Where(item => item.StaffRecordId == staff.Id)
            .OrderByDescending(item => item.LoginTimeIndia)
            .ToListAsync(cancellationToken);

        var nowIndia = IndiaNow();

        var entries = records.Select(record =>
        {
            // Calculate duration from India-local timestamps.
            var endTimeIndia = record.LogoutTimeIndia ?? nowIndia;
            var hours = Math.Max(
                0,
                (endTimeIndia - record.LoginTimeIndia).TotalHours);

            return new StaffAttendanceEntryResponse
            {
                StaffId = staff.StaffId,
                LoginTimeIndia = ToIndiaDateTimeOffset(record.LoginTimeIndia),
                LogoutTimeIndia = record.LogoutTimeIndia.HasValue
                    ? ToIndiaDateTimeOffset(record.LogoutTimeIndia.Value)
                    : null,
                WorkedHours = Math.Round((decimal)hours, 2)
            };
        }).ToList();

        return Ok(new StaffAttendanceResponse
        {
            StaffId = staff.StaffId,
            TimeZone = "India Standard Time (IST, UTC+05:30)",
            TotalWorkedHours = entries.Sum(entry => entry.WorkedHours),
            Records = entries
        });
    }

    private static DateTime IndiaNow() =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, IndiaTimeZone);

    private static DateTimeOffset ToIndiaDateTimeOffset(DateTime indiaLocalTime)
    {
        var unspecifiedTime = DateTime.SpecifyKind(
            indiaLocalTime,
            DateTimeKind.Unspecified);

        return new DateTimeOffset(
            unspecifiedTime,
            IndiaTimeZone.GetUtcOffset(unspecifiedTime));
    }

    // GET api/staff
    [Authorize(Policy = AccessPolicies.StaffRead)]
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var staff = await _db.Staff
            .AsNoTracking()
            .Include(item => item.Roles)
                .ThenInclude(item => item.Role)
            .OrderBy(item => item.Id)
            .ToListAsync(cancellationToken);

        return Ok(staff.Select(item => ToResponse(item)));
    }

    // GET api/staff/{id}
    [Authorize(Policy = AccessPolicies.StaffRead)]
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(
        int id,
        CancellationToken cancellationToken)
    {
        var staff = await _db.Staff
            .AsNoTracking()
            .Include(item => item.Roles)
                .ThenInclude(item => item.Role)
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);

        return staff is null ? NotFound() : Ok(ToResponse(staff));
    }

    // PUT api/staff/{id}
    [Authorize(Policy = AccessPolicies.StaffUpdate)]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(
        int id,
        [FromBody] UpdateStaffRequest request,
        CancellationToken cancellationToken)
    {
        var staff = await _db.Staff
            .Include(item => item.Roles)
                .ThenInclude(item => item.Role)
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);

        if (staff is null)
        {
            return NotFound();
        }

        var wasActive = staff.IsActive;
        if (staff.Roles.Any(item => AccessRoles.IsManagement(item.Role.Name)) &&
            !HasPermission(AccessPermissions.ManagementRoleAssign))
        {
            return Forbid();
        }

        var email = NormalizeEmail(request.Email);

        if (await _db.Staff.AnyAsync(
                item => item.Email == email && item.Id != id,
                cancellationToken))
        {
            return Conflict(new { message = "This email is already created." });
        }

        staff.DisplayName = request.DisplayName.Trim();
        staff.Email = email;
        staff.PhoneNumber = request.PhoneNumber.Trim();
        staff.IsActive = request.IsActive;

        if (request.RoleNames is not null)
        {
            var requestedRoleNames = NormalizeRoleNames(request.RoleNames);
            if (requestedRoleNames.Count == 0)
                return BadRequest(new { message = "At least one role must be assigned." });

            if (requestedRoleNames.Any(AccessRoles.IsManagement) &&
                !HasPermission(AccessPermissions.ManagementRoleAssign))
            {
                return Forbid();
            }

            if (staff.Roles.Any(item => AccessRoles.IsManagement(item.Role.Name)) &&
                !HasPermission(AccessPermissions.ManagementRoleAssign))
            {
                return Forbid();
            }

            var newRoles = await FindRolesAsync(requestedRoleNames, cancellationToken);
            if (newRoles is null)
                return BadRequest(new { message = "One or more selected roles do not exist." });

            if (staff.Roles.Any(item => item.Role.Name == AccessRoles.Ceo) &&
                !requestedRoleNames.Contains(AccessRoles.Ceo, StringComparer.Ordinal) &&
                await _db.StaffRoles.CountAsync(
                    item => item.Role.Name == AccessRoles.Ceo && item.Staff.IsActive,
                    cancellationToken) <= 1)
            {
                return Conflict(new { message = "The last CEO role cannot be removed." });
            }

            var requestedRoleIds = newRoles.Select(role => role.Id).ToHashSet();
            foreach (var currentRole in staff.Roles
                         .Where(item => !requestedRoleIds.Contains(item.RoleId))
                         .ToList())
            {
                staff.Roles.Remove(currentRole);
                _db.StaffRoles.Remove(currentRole);
            }

            var currentRoleIds = staff.Roles.Select(item => item.RoleId).ToHashSet();
            foreach (var role in newRoles.Where(item => !currentRoleIds.Contains(item.Id)))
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
        }

        if (!string.IsNullOrWhiteSpace(request.Password))
        {
            staff.PasswordHash = _passwordHasher.HashPassword(staff, request.Password);
        }

        if (wasActive != staff.IsActive || request.RoleNames is not null)
            staff.AuthorizationVersion++;

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is SqlException sqlException &&
                  (sqlException.Number == 2601 || sqlException.Number == 2627))
        {
            return Conflict(new { message = "This email is already created." });
        }

        return Ok(ToResponse(staff));
    }

    // DELETE api/staff/{id}: deactivate; retain staff ID and attendance history.
    [Authorize(Policy = AccessPolicies.StaffDeactivate)]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Deactivate(
        int id,
        CancellationToken cancellationToken)
    {
        var staff = await _db.Staff
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);

        if (staff is null)
        {
            return NotFound();
        }

        var currentRoleNames = await _db.StaffRoles
            .Where(item => item.StaffId == staff.Id)
            .Select(item => item.Role.Name)
            .ToListAsync(cancellationToken);
        if (currentRoleNames.Contains(AccessRoles.Ceo, StringComparer.Ordinal) &&
            await _db.StaffRoles.CountAsync(
                item => item.Role.Name == AccessRoles.Ceo && item.Staff.IsActive,
                cancellationToken) <= 1)
        {
            return Conflict(new { message = "The last CEO account cannot be deactivated." });
        }

        staff.IsActive = false;
        staff.AuthorizationVersion++;
        await _db.SaveChangesAsync(cancellationToken);

        return NoContent();
    }

    private int? CurrentStaffDatabaseId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(value, out var id) ? id : null;
    }

    private static string NormalizeEmail(string email) =>
        email.Trim().ToLowerInvariant();

    private bool HasPermission(string permission) =>
        User.HasClaim("permission", permission);

    private static List<string> NormalizeRoleNames(IEnumerable<string>? roleNames)
    {
        return (roleNames ?? [])
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Select(AccessRoles.Normalize)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private async Task<List<AccessRole>?> FindRolesAsync(
        IReadOnlyCollection<string> roleNames,
        CancellationToken cancellationToken)
    {
        var roles = await _db.AccessRoles
            .Where(role => roleNames.Contains(role.Name))
            .ToListAsync(cancellationToken);

        return roles.Count == roleNames.Count ? roles : null;
    }

    private async Task RevokeCurrentTokenAsync(CancellationToken cancellationToken)
    {
        var tokenId = User.FindFirstValue("jti");
        if (string.IsNullOrWhiteSpace(tokenId))
            return;

        var expiresAtUtc = DateTime.UtcNow.AddMinutes(20);
        var expValue = User.FindFirstValue("exp");
        if (long.TryParse(expValue, out var unixSeconds))
            expiresAtUtc = DateTimeOffset.FromUnixTimeSeconds(unixSeconds).UtcDateTime;

        if (!await _db.RevokedTokens.AnyAsync(item => item.TokenId == tokenId, cancellationToken))
        {
            _db.RevokedTokens.Add(new RevokedToken
            {
                TokenId = tokenId,
                ExpiresAtUtc = expiresAtUtc
            });
            await _db.SaveChangesAsync(cancellationToken);
        }
    }

    // Never include PasswordHash in API output.
    private static StaffResponse ToResponse(
        Staff staff,
        IEnumerable<string>? roleNames = null) =>
        new()
        {
            Id = staff.Id,
            StaffId = staff.StaffId,
            DisplayName = staff.DisplayName,
            Email = staff.Email,
            PhoneNumber = staff.PhoneNumber,
            IsActive = staff.IsActive,
            RoleNames = (roleNames ?? staff.Roles.Select(item => item.Role.Name))
                .Distinct(StringComparer.Ordinal)
                .OrderBy(name => name)
                .ToList()
        };
}




