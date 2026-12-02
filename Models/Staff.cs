using Microsoft.AspNetCore.Identity;

namespace Whisk_Bliss.Models
{
	public class Staff : IdentityUser
	{
		public string DisplayName { get; set; } = "";
		public bool IsActive { get; set; } = true;
		public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
	}
}
