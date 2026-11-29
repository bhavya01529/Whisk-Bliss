namespace Whisk_Bliss.Models
{
	public class Order
	{
		public int Id { get; set; }
		public string OrderNumber { get; set; }
		public int CustomerId { get; set; }
		public DateTime CreatedAt { get; set; }
		public DateTime? PickupTime { get; set; }

		public string FulfillmentType { get; set; } = "Pickup";
		public string? DeliveryAddress { get; set; } 
		public string? DeliveryInstructions { get; set; }



		public string Status { get; set; } = "Pending";
		public decimal Subtotal { get; set; }
		public decimal Tax { get; set; }
		public decimal Total { get; set; }
		public string? Notes { get; set; }

		public Customer? customer { get; set; }
		public List<OrderItem> Items { get; set; } = [];
	}
}
