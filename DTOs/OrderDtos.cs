namespace Whisk_Bliss.DTOs
{
	public class CreateOrderItemOptionDto
	{
		public string OptionName { get; set; } = "";
		public string ChoiceName { get; set; } = "";
		public decimal AdditionalPrice { get; set; }
	}

	public class CreateOrderItemDto
	{
		public int MenuItemId { get; set; }
		public string? ItemName { get; set; }
		public decimal UnitPrice { get; set; }
		public int Quantity { get; set; }
		public string? SpecialInstructions { get; set; }
		public List<CreateOrderItemOptionDto> Options { get; set; } = [];
	}

	public class CreateOrderDto
	{
		public int CustomerId { get; set; }
		public DateTime? PickupTime { get; set; }
		public string FulfillmentType { get; set; } = "Pickup";
		public string? DeliveryAddress { get; set; }
		public string? DeliveryInstructions { get; set; }
		public string? Notes { get; set; }
		public List<CreateOrderItemDto> Items { get; set; } = [];
	}

	public class UpdateOrderStatusDto
	{
		public string Status { get; set; } = "";
		public string? FulfillmentType { get; set; }
		public string? Notes { get; set; }
	}

	public class OrderItemOptionResponseDto
	{
		public int Id { get; set; }
		public string OptionName { get; set; } = "";
		public string ChoiceName { get; set; } = "";
		public decimal AdditionalPrice { get; set; }
	}

	public class OrderItemResponseDto
	{
		public int Id { get; set; }
		public int MenuItemId { get; set; }
		public string? ItemName { get; set; }
		public decimal UnitPrice { get; set; }
		public int Quantity { get; set; }
		public decimal LineTotal { get; set; }
		public string? SpecialInstructions { get; set; }
		public List<OrderItemOptionResponseDto> Options { get; set; } = [];
	}

	public class OrderNotificationDto
	{
		public int OrderId { get; set; }
		public string OrderNumber { get; set; } = "";
		public string CustomerName { get; set; } = "";
		public decimal Total { get; set; }
		public DateTime CreatedAt { get; set; }
	}



	public class OrderResponseDto
	{
		public int Id { get; set; }
		public string OrderNumber { get; set; } = "";
		public int CustomerId { get; set; }
		public string CustomerName { get; set; } = "";
		public string Address { get; set; } = "";
		public DateTime CreatedAt { get; set; }
		public DateTime? PickupTime { get; set; }
		public string FulfillmentType { get; set; } = "Pickup";
		public string? DeliveryInstructions { get; set; }
		public string Status { get; set; } = "Pending";
		public decimal Subtotal { get; set; }
		public decimal Tax { get; set; }
		public decimal Total { get; set; }
		public string? Notes { get; set; }
		public List<OrderItemResponseDto> Items { get; set; } = [];
	}
}
