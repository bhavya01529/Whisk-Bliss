namespace Whisk_Bliss.Models
{
	public class ProductOption
	{
		public int Id { get; set; }
		public int menuItemId { get; set; }
		public string? Name { get; set; }
		public bool isRequired { get; set; }


		public MenuItem? MenuItem { get; set; }
		public List<ProductOptionChoice> Choice { get; set; } = [];

	}


	public class ProductOptionChoice
	{
		public int Id { get; set; }
		public int ProductOptionId { get; set; }
		public string? Name { get; set; }
		public decimal AdditionalPrice { get; set; }

		public ProductOption? ProductOption { get; set; }
	}
}
