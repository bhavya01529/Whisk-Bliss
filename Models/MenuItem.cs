namespace Whisk_Bliss.Models
{
	public class MenuItem
	{
		public int Id { get; set; }
		public int categoryId { get; set; }
		public string? CategoryName { get; set; }
		public string Name { get; set; } = "";
		public string? Description { get; set; }
		public decimal basePrice { get; set; }
		public string? ImageUrl { get; set; }
		public bool isAvailable { get; set; }
		public bool isActive { get; set; }
		public DateTime CreatedAt { get; set; } 
		public DateTime? UpdatedAt { get; set; }

		public Category? category { get; set; }
		public List<ProductOption> productOptions { get; set; } = [];
	}
}
