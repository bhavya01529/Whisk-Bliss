using System.ComponentModel.DataAnnotations;

namespace Whisk_Bliss.DTOs
{
	public class CreateStaffRequest
	{
		
		public string DisplayName { get; set; } = string.Empty;

		[EmailAddress]
		public string Email { get; set; } = string.Empty;

		[Required]
		public string password { get; set; } = string.Empty;
		//public string Role { get; set; } = "Staff";
	}

	public sealed class UpdateStaffRequest
	{
		public string DisplayName { get; set; } = string.Empty;

		[EmailAddress]
		public string Email { get; set; } = string.Empty;
		//public string Role { get; set; } = "Staff";
		public bool IsActive { get; set; } 
	}

	public sealed class StaffRequest
	{
		[EmailAddress]
		public string Email { get; set; } = string.Empty;
		[Required]
		public string Password { get; set; } = string.Empty;
	}

	public sealed class StaffResponse
	{
		public string Id { get; set; } = string.Empty;
		public string DisplayName { get; set; } = string.Empty;
		public string Email { get; set; } = string.Empty;
		public string Role { get; set; } = string.Empty;
		public bool IsActive { get; set; }
		public DateTime CreatedAt { get; set; }
	}
}
