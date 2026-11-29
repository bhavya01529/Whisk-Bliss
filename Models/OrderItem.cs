namespace Whisk_Bliss.Models
{
	public class OrderItem
	{
		public int Id { get; set; }
		public int OrderId { get; set; }
		public int MenuItemId { get; set; }
		public string? ItemName { get; set; }
		public decimal UnitPrice { get; set; }
		public int Quantity { get; set; }
		public decimal LineTotal { get; set; }
		public string? SpecialInstructions { get; set; }

		public Order? order { get; set; }
		public MenuItem? menuItem { get; set; }
		public List<OrderItemOption> Options { get; set; } = [];
	}
}
