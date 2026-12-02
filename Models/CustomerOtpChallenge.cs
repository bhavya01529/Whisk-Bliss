namespace Whisk_Bliss.Models
{
	public class CustomerOtpChallenge
	{
		public int Id { get; set; }
		public int CustomerId { get; set; }
		public string Purpose { get; set; } = "";


		public string CodeHash { get; set; } = "";
		public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
		public DateTime ExpiresAtUtc { get; set; }
		public int FailedAttempts { get; set; }

		public Customer? Customers { get; set; }
	}
}
