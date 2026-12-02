using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Whisk_Bliss.DTOs;
using Whisk_Bliss.Models;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;

namespace Whisk_Bliss.Controllers
{
	[Route("api/staff")]
	[ApiController]
	[Authorize] // start for here new 
	public class StaffController : ControllerBase
	{
		private readonly UserManager<Staff> _userManager;
		private readonly RoleManager<IdentityRole> _roleManager;
		private readonly IConfiguration _configuration;

		public StaffController(UserManager<Staff> userManager, RoleManager<IdentityRole> roleManager, IConfiguration configuration)
		{
			_userManager = userManager;
			_roleManager = roleManager;
			_configuration = configuration;
		}

		[HttpGet]
		public async Task<IActionResult> GetAll()
		{
			var staffList = _userManager.Users.OrderBy(staff => staff.DisplayName).ToList();

			var response = new List<StaffResponse>();

			foreach(var staff in staffList)
			{
				response.Add(await ToResponse(staff));
			}

			return Ok(response);
		}

		[HttpGet("{id}")]
		public async Task<IActionResult> GetById(string id)
		{
			var staff = await _userManager.FindByIdAsync(id);

			if (staff is null)
			{
				return NotFound(new { message = "Staff account not found." });
			}

			return Ok(await ToResponse(staff));
		}

		[HttpPost]
		public async Task<IActionResult> Create([FromBody] CreateStaffRequest request)
		{
			var email = request.Email.Trim();

			var existingStaff = await _userManager.FindByEmailAsync(email);
			if (existingStaff is not null)
			{
				return Conflict(new { message = "That email is already in use." });
			}

			var staff = new Staff
			{
				DisplayName = request.DisplayName.Trim(),
				Email = email,
				UserName = email,
				IsActive = true,
				EmailConfirmed = true
			};

			var createResult = await _userManager.CreateAsync(staff, request.password);

			if (!createResult.Succeeded)
			{
				return BadRequest(new
				{
					error = createResult.Errors.Select(error => error.Description)
				});
			}


			var roleResult = await _userManager.AddToRoleAsync(staff, "Staff");

			if (!roleResult.Succeeded)
			{
				await _userManager.DeleteAsync(staff);

				return BadRequest(new
				{
					error = roleResult.Errors.Select(error => error.Description)
				});
			}

			return CreatedAtAction(
				nameof(GetById),
				new { id = staff.Id },
				await ToResponse(staff));
		}

		[HttpPut("{id}")]
		public async Task<IActionResult> Update(string id, [FromBody] UpdateStaffRequest request)
		{
			var staff = await _userManager.FindByIdAsync(id);

			if (staff is null)
			{
				return NotFound(new { message = "Staff account not found." });
			}

			var email = request.Email.Trim();

			var otherAccountUsingEmail = await _userManager.FindByEmailAsync(email);
			if (otherAccountUsingEmail is not null && otherAccountUsingEmail.Id != staff.Id)
			{
				return Conflict(new { message = "That email is already in use." });
			}

			staff.DisplayName = request.DisplayName.Trim();
			staff.IsActive = request.IsActive;

			var emailResult = await _userManager.SetEmailAsync(staff, email);
			if (!emailResult.Succeeded)
			{
				return BadRequest(new
				{
					error = emailResult.Errors.Select(error => error.Description)
				});
			}

			var usernameResult = await _userManager.SetUserNameAsync(staff, email);
			if (!usernameResult.Succeeded)
			{
				return BadRequest(new
				{
					errors = usernameResult.Errors.Select(error => error.Description)
				});
			}

			// Prevent on inactive staff account from singing in.
			staff.LockoutEnabled = true;
			staff.LockoutEnd = request.IsActive ? null : DateTimeOffset.MaxValue;

			var updateresult = await _userManager.UpdateAsync(staff);

			if (!updateresult.Succeeded)
			{
				return BadRequest(new
				{
					errors = updateresult.Errors.Select(error => error.Description)
				});
			}

			await _userManager.UpdateSecurityStampAsync(staff);

			return Ok(await ToResponse(staff));
		}



		public async Task<IActionResult> Deactivate(string id)
		{
			var staff = await _userManager.FindByIdAsync(id);

			if (staff is null)
			{
				return NotFound(new { message = "staff account not found." });
			}

			staff.IsActive = false;
			staff.LockoutEnabled = true;
			staff.LockoutEnd = DateTimeOffset.MaxValue;

			var result = await _userManager.UpdateAsync(staff);

			if (!result.Succeeded)
			{
				return BadRequest(new
				{
					errors = result.Errors.Select(error => error.Description)
				});
			}

			await _userManager.UpdateSecurityStampAsync(staff);

			return NoContent();

		}


		public async Task<IActionResult> CreateFirstAdmin([FromHeader(Name = "X-Setup-Key")] string? setupKey, [FromBody] CreateStaffRequest request)
		{
			var configuredKey = _configuration["StaffBootsstrap:Key"];

			if (string.IsNullOrWhiteSpace(configuredKey) || string.IsNullOrWhiteSpace(setupKey) || !CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(configuredKey), Encoding.UTF8.GetBytes(setupKey)))
			{
				return Unauthorized(new { message = "Invalid setup key." });
			}

			// Only allow this setup action while there are no staff accounts.
			if (await _userManager.Users.AnyAsync())
			{
				return Conflict(new { message = "The first Admin account already exists." });
			}

			foreach(var rolename in new[] { "Admin", "Staff" })
			{

			}
		}




		private async Task<StaffResponse> ToResponse(Staff staff)
		{
			var roles = await _userManager.GetRolesAsync(staff);

			return new StaffResponse
			{
				Id = staff.Id,
				DisplayName = staff.DisplayName,
				Email = staff.Email ?? string.Empty,
				IsActive = staff.IsActive,
				Role = roles.FirstOrDefault() ?? "Staff"
			};
		}
		


	}
}
