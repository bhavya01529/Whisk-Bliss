namespace Whisk_Bliss.Models
{
	public class Customer
	{
		public int Id { get; set; }
		public string Name { get; set; } = "";
		public string? Email { get; set; }
		public string? PhoneNo { get; set; }
		public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

		public List<Order> orders { get; set; } = [];

	}
}
