namespace Whisk_Bliss.Models
{
	public class ProductOptionChoice
	{
			public int Id { get; set; }
			public int ProductOptionId { get; set; }
			public string? Name { get; set; }
			public decimal AdditionalPrice { get; set; }

			public ProductOption? ProductOption { get; set; }
	}
}
