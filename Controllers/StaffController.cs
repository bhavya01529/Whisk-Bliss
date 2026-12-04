using System.Security.Claims;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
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

    public StaffController(
        MyDbContext db,
        IPasswordHasher<Staff> passwordHasher,
        IJwtTokenService jwtTokenService)
    {
        _db = db;
        _passwordHasher = passwordHasher;
        _jwtTokenService = jwtTokenService;
    }

    // Public registration. StaffId is assigned by the server after insert.
    [AllowAnonymous]
    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreateStaffRequest request,
        CancellationToken cancellationToken)
    {
        var email = NormalizeEmail(request.Email);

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
        _db.Staff.Add(staff);

        try
        {
            await _db.SaveChangesAsync(cancellationToken);

            // Id is a non-reused SQL identity; formatting it creates WB01, WB02, ...
            staff.StaffId = $"WB{staff.Id:00}";
            await _db.SaveChangesAsync(cancellationToken);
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

        var token = _jwtTokenService.CreateStaffToken(staff);
        return Ok(new
        {
            accessToken = token.AccessToken,
            tokenType = token.TokenType,
            expiresAtUtc = token.ExpiresAtUtc,
            staff = ToResponse(staff)
        });
    }

    // POST api/staff/logout: closes this staff member's open attendance record.
    [HttpPost("logout")]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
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
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var staff = await _db.Staff
            .AsNoTracking()
            .OrderBy(item => item.Id)
            .ToListAsync(cancellationToken);

        return Ok(staff.Select(ToResponse));
    }

    // GET api/staff/{id}
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(
        int id,
        CancellationToken cancellationToken)
    {
        var staff = await _db.Staff
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);

        return staff is null ? NotFound() : Ok(ToResponse(staff));
    }

    // PUT api/staff/{id}
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(
        int id,
        [FromBody] UpdateStaffRequest request,
        CancellationToken cancellationToken)
    {
        var staff = await _db.Staff
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);

        if (staff is null)
        {
            return NotFound();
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

        if (!string.IsNullOrWhiteSpace(request.Password))
        {
            staff.PasswordHash = _passwordHasher.HashPassword(staff, request.Password);
        }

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

        staff.IsActive = false;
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

    // Never include PasswordHash in API output.
    private static StaffResponse ToResponse(Staff staff) =>
        new()
        {
            Id = staff.Id,
            StaffId = staff.StaffId,
            DisplayName = staff.DisplayName,
            Email = staff.Email,
            PhoneNumber = staff.PhoneNumber,
            IsActive = staff.IsActive
        };
}




