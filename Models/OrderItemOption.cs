using Whisk_Bliss.Models;

namespace Whisk_Bliss.Models
{
	public class OrderItemOption
	{
		public int Id { get; set; }
		public int OrderItemId { get; set; }

		public string OptionName { get; set; } = "";
		public string ChoiceName { get; set; } = "";
		public decimal AdditionalPrice { get; set; }

		public OrderItem? OrderItem { get; set; }
	}
}

//Category          1 ─── many MenuItems
//MenuItem          1 ─── many ProductOptions
//ProductOption     1 ─── many ProductOptionChoices
//Customer          1 ─── many Orders
//Order             1 ─── many OrderItems
//OrderItem         1 ─── many OrderItemOptions
//MenuItem          1 ─── many OrderItems


