//using Microsoft.AspNetCore.Http;
//using Microsoft.AspNetCore.Mvc;
//using Microsoft.EntityFrameworkCore;
//using Whisk_Bliss.Data;
//using Whisk_Bliss.DTOs;
////using Whisk_Bliss.DTOs.Orders;
//using Whisk_Bliss.Models;

//namespace Whisk_Bliss.Controllers
//{
//	[Route("api/[controller]")]
//	[ApiController]
//	public class OrdersController : ControllerBase
//	{
//		private const decimal GstRate = 0.08m;
//		private static readonly string[] AllowedStatuses = ["Pending", "Confirmed", "Cancelled"];

//		private readonly DbContext _context;

//		public OrdersController(DbContext context)
//		{
//			_context = context;
//		}

//		public async Task<ActionResult<OrderResponseDto>> CreateOrder([FromBody] CreateOrderDto dto)
//		{
//			if (dto.Items == null || dto.Items.Count == 0)
//			{
//				return BadRequest("Order must contain at least one item.");
//			}

//			var customer = await _context.Customers.FindAsync(dto.CustomerId);
//			if (customer == null)
//			{
//				return NotFound($"Customer with ID {dto.CustomerId} not found.");
//			}

//			var order = new Order
//			{
//				OrderNumber = GenerateOrderNumber(),
//				CustomerId = dto.CustomerId,
//				CreatedAt = DateTime.UtcNow,
//				PickupTime = dto.PickupTime,
//				FulfillmentType = string.IsNullOrWhiteSpace(dto.FulfillmentType) ? "Pickup" : dto.FulfillmentType,
//				DeliveryAddress = !string.IsNullOrWhiteSpace(dto.DeliveryAddress) ? dto.DeliveryAddress : GetCustomerAddressFallback(customer),
//				DeliveryInstructions = dto.DeliveryInstructions,
//				Status = "Pending",
//				Notes = dto.Notes
//			};

//			decimal subtotal = 0m;

//			foreach (var itemDto in dto.Items)
//			{
//				if (itemDto.Quantity <= 0)
//				{
//					return BadRequest("Item quantity must be greater than zero.");
//				}

//				var menuItem = await _context.MenuItems.FindAsync(itemDto.MenuItemId);

//				if (menuItem == null)
//				{
//					return NotFound($"MenuItem with ID {itemDto.MenuItemId} Not Found.");
//				}

//				decimal unitPrice = GetMenuItemPrice(menuItem, itemDto.UnitPrice);

//				string itemName = GetMenuItemName(menuItem, itemDto.ItemName);

//				var orderItem = new OrderItem
//				{
//					MenuItemId = itemDto.MenuItemId,
//					ItemName = itemName,
//					UnitPrice = unitPrice,
//					Quantity = itemDto.Quantity,
//					SpecialInstructions = itemDto.SpecialInstructions
//				};

//				decimal optionPerUnit = 0m;

//				foreach (var optDto in itemDto.Options)
//				{
//					var option = new OrderItemOption
//					{
//						OptionName = optDto.OptionName,
//						ChoiceName = optDto.ChoiceName,
//						AdditionalPrice = optDto.AdditionalPrice
//					};
//					optionPerUnit += optDto.AdditionalPrice;
//					orderItem.Options.Add(option);
//				}

//				orderItem.LineTotal = Math.Round((unitPrice + optionsPerUnit) * itemDto.Quantity, 2);
//				subtotal += orderItem.LineTotal;
//				order.Items.Add(orderItem);
//			}

//			order.Subtotal = Math.Round(subtotal, 2);
//			order.Tax = Math.Round(order.Subtotal * GstRate, 2);
//			order.Total = Math.Round(order.Subtotal + order.Tax, 2);

//			_context.Orders.Add(order);
//			await _context.SaveChangesAsync();

//			var created = await LoadOrderWithDetails(order.Id);
//			return CreatedAtAction(nameof(GetOrderById), new { id = order.Id }, MapTotResponse(created!));
//		}

//		// GET: api/orders (Staff views all orders, optionally filtered by ?status= Pending
//		[HttpGet]
//		public async Task<ActionResult<IEnumerable<OrderResponseDto>>> GetAllOrders([FromQuery] string? status = null)
//		{
//			var query = _context.Orders.Include(o => o.customer).Include(o => o.Items).ThenInclude(i => i.Options).AsQueryable();

//			if (!string.IsNullOrWhiteSpace(status))
//			{
//				query = query.Where(o => o.Status.ToLower() == status.ToLower());
//			}

//			var orders = await query.OrderByDescending(o => o.CreatedAT).ToListAsync();

//			return Ok(orders.Select(MapToResponseDto));
//		}

//		// GET: api/orders/customer/{customerId} (Customer views their orders & live status)
//		[HttpGet("customer/{customerId:int}")]
//		public async Task<ActionResult<IEnumerable<OrderResponseDto>>> GetCustomerOrders(int customerId)
//		{
//			var orders = await _context.Orders
//				.Include(o => o.Customer)
//				.Include(o => o.Items)
//					.ThenInclude(i => i.Options)
//				.Where(o => o.CustomerId == customerId)
//				.OrderByDescending(o => o.CreatedAt)
//				.ToListAsync();

//			return Ok(orders.Select(MapToResponseDto));
//		}

//		//PUT: api/orders/{id}/status (Staff confirm or cancels an order)
//		[HttpPut("{id:int}/status")]
//		public async Task<ActionResult<OrderResponseDto>> UpdateOrderStatus(int id, [FromBody] UpdateOrderStatusDto dto)
//		{
//			var normalizedStatus = NormalizeStatus(dto.Status);
//			if (normalizedStatus == null)
//			{
//				return BadRequest("Invalid status. Use 'Pending', 'Confirmed', or 'Cancelled'. ");
//			}

//			var order = await LoadOrderWithDetails(id);

//			if (order == null)
//			{
//				return NotFound($"Order with ID {id} not found.");
//			}

//			order.Status = normalizedStatus;

//			if (dto.Notes != null)
//			{
//				order.Notes = dto.Notes;
//			}

//			order.Status = normalizedStatus;
//			if (dto.Notes != null)
//			{
//				order.Notes = dto.Notes;
//			}

//			await _context.SaveChangesAsync();

//			return Ok(MapToResponseDto(order));
//		}

//		//DELETE: api/orders/{id} (Staff deletes an order)
//		[HttpDelete("{id:int}")]
//		public async Task<IActionResult> DeleteOrder(int id)
//		{
//			var order = await _context.Orders.Include(o => o.Items).ThenInclude(i => i.Options).FirstOrDefaultAsync(o => o.Id == id);

//			if (order == null)
//			{
//				return NotFound($"Order with ID {id} not found.");
//			}

//			_context.Orders.Remove(order);

//			await _context.SaveChangesAsync();

//			return NoContent();
//		}

//		private async Task<Order?> LoadOrderWithDetails(int id)
//		{
//			return await _context.Orders
//				.Include(o => o.customer)
//				.Include(o => o.Items)
//					 .ThenInclude(i => i.Options)
//				.FirstOrDefaultAsync(o => o.Id == id);
//		}

//		private static OrderResponseDto MapToResponseDto(Order order)
//		{
//			var customerName = order.customer != null ? GetCustomerName(order.customer) : $"Customer #{order.CustomerId}";

//			var address = !string.IsNullOrWhiteSpace(order.DeliveryAddress) ? order.DeliveryAddress! : (order.customer != null ? GetCustomerAddressFallback(order.customer) : "Pickup at store");

//			return new OrderResponseDto
//			{
//				Id = order.Id,
//				OrderNumber = order.OrderNumber,
//				CustomerId = order.CustomerId,
//				CustomerName = customerName,
//				Address = address,
//				CreatedAt = order.CreatedAt,
//				PickupTime = order.PickupTime,
//				FulfillmentType = order.FulfillmentType,
//				DeliveryInstructions = order.DeliveryInstructions,
//				Status = order.Status,
//				Subtotal = order.Subtotal,
//				Tax = order.Tax,
//				Total = order.Total,
//				Notes = order.Notes,
//				Items = order.Items.Select(i => new OrderItemResponseDto
//				{
//					Id = i.Id,
//					MenuItemId = i.MenuItemId,
//					ItemName = i.ItemName,
//					UnitPrice = i.UnitPrice,
//					Quantity = i.Quantity,
//					LineTotal = i.LineTotal,
//					SpecialInstructions = i.SpecialInstructions,
//					Options = i.Options.Select(opt => new OrderItemOptionResponseDto
//					{
//						Id = opt.Id,
//						OptionName = opt.OptionName,
//						ChoiceName = opt.ChoiceName,
//						AdditionalPrice = opt.AdditionalPrice
//					}).ToList()
//				}).ToList()
//			};
//		}

//		private static string? NormalizeStatus(string? rawStatus)
//		{
//			if (string.IsNullOrWhiteSpace(rawStatus)) return null;

//			return rawStatus.Trim().ToLower() switch
//			{
//				"pending" => "Pending",
//				"confirm" or "confirmed" => "Confirmed",
//				"cancel" or "cancelled" or "canceled" => "Cancelled",
//				_ => AllowedStatuses.FirstOrDefault(s => s.Equals(rawStatus.Trim(), StringComparison.OrdinalIgnoreCase))
//			};
//		}

//		private static string GenerateOrderNumber()
//		{
//			var randomPart = Random.Shared.Next(1000, 9999);
//			return $"WB-{DateTime.UtcNow:yyyyMMdd}-{randomPart}";
//		}

//		//Reflection helper so this compiles cleanly even before sharing customer & MenuItem definitions
//		private static string GetCustomerName(Customer customer)
//		{
//			var fullName = customer.GetType().GetProperty("FullName")?.GetValue(customer)?.ToString()
//				?? customer.GetType().GetProperty("Name")?.GetValue(customer)?.ToString();
//			return string.IsNullOrWhiteSpace(fullName) ? "Customer" : fullName;
//		}

//		private static string GetCustomerAddressFallback(Customer customer)
//		{
//			var addr = customer.GetType().GetProperty("Address")?.GetValue(customer)?.ToString()
//				?? customer.GetType().GetProperty("DeliveryAddress")?.GetValue(customer)?.ToString();
//			return string.IsNullOrWhiteSpace(addr) ? "" : addr;
//		}

//		private static string GetMenuItemName(MenuItem menuItem, string? fallbackName)
//		{
//			var name = menuItem.GetType().GetProperty("Name")?.GetValue(menuItem)?.ToString()
//				?? menuItem.GetType().GetProperty("Title")?.GetValue(menuItem)?.ToString();
//			return !string.IsNullOrWhiteSpace(name) ? name : (fallbackName ?? "Item");
//		}

//		private static decimal GetMenuItemPrice(MenuItem menuItem, decimal fallbackPrice)
//		{
//			var priceProp = menuItem.GetType().GetProperty("Price")
//				?? menuItem.GetType().GetProperty("UnitPrice")
//				?? menuItem.GetType().GetProperty("BasePrice");

//			if (priceProp?.GetValue(menuItem) is decimal d && d > 0)
//			{
//				return d;
//			}
//			return fallbackPrice;
//		}


//	}
//}

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Whisk_Bliss.DTOs;
//using Whisk_Bliss.DTOs.Orders;
using Whisk_Bliss.Models;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Whisk_Bliss.Data;
using Whisk_Bliss.Services;
using System.Data;

namespace Whisk_Bliss.Controllers
{
	[ApiController]
	[Route("api/[controller]")]
	public class OrdersController : ControllerBase
	{
		private const decimal GstRate = 0.18m;
		private static readonly string[] AllowedStatuses = ["Pending", "Confirmed", "Cancelled"];

		// Replace YourDbContextName with your actual DbContext class name
		private readonly MyDbContext _context;

		public OrdersController(MyDbContext context)
		{
			_context = context;
		}

		[Authorize(AuthenticationSchemes = JwtSchemes.Customer)]
		[HttpPost]
		public async Task<ActionResult<OrderResponseDto>> CreateOrder([FromBody] CreateOrderDto dto)
		{
			var signedInCustomerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
			if (!int.TryParse(signedInCustomerId, out var authenticatedCustomerId) ||
				authenticatedCustomerId != dto.CustomerId)
			{
				return Forbid();
			}

			if (dto.Items == null || dto.Items.Count == 0)
				return BadRequest("Order must contain at least one item.");

			var customer = await _context.Customers.FindAsync(dto.CustomerId);
			if (customer == null)
				return NotFound($"Customer with ID {dto.CustomerId} not found.");

			// Serialize the availability check and order insert with product updates.
			// A product made unavailable before this transaction cannot be purchased
			// from a stale browser cart.
			await using var transaction = await _context.Database.BeginTransactionAsync(
				IsolationLevel.Serializable);

			var requestedIds = dto.Items.Select(item => item.MenuItemId).Distinct().ToArray();
			var menuItems = await _context.MenuItems
				.Include(item => item.category)
				.Where(item => requestedIds.Contains(item.Id))
				.ToDictionaryAsync(item => item.Id);

			var missingIds = requestedIds.Where(id => !menuItems.ContainsKey(id)).ToArray();
			if (missingIds.Length > 0)
				return NotFound(new { message = $"Product ID(s) {string.Join(", ", missingIds)} were not found." });

			var unavailableNames = menuItems.Values
				.Where(item => !item.isActive || !item.isAvailable || item.category?.isActive != true)
				.Select(item => item.Name)
				.ToArray();
			if (unavailableNames.Length > 0)
				return Conflict(new
				{
					message = $"These products are currently unavailable: {string.Join(", ", unavailableNames)}. Remove them from your cart and try again.",
					unavailableProducts = unavailableNames
				});

			var selectedChoiceRows = await _context.ProductOptionChoice
				.Include(choice => choice.ProductOption)
				.Where(choice => choice.ProductOption != null &&
					requestedIds.Contains(choice.ProductOption.menuItemId))
				.ToListAsync();

			var order = new Order
			{
				OrderNumber = GenerateOrderNumber(),
				CustomerId = dto.CustomerId,
				CreatedAt = DateTime.UtcNow,
				PickupTime = dto.PickupTime,
				FulfillmentType = string.IsNullOrWhiteSpace(dto.FulfillmentType) ? "Pickup" : dto.FulfillmentType,
				DeliveryAddress = !string.IsNullOrWhiteSpace(dto.DeliveryAddress)
					? dto.DeliveryAddress
					: GetCustomerAddressFallback(customer),
				DeliveryInstructions = dto.DeliveryInstructions,
				Status = "Pending",
				Notes = dto.Notes
			};

			decimal subtotal = 0m;

			foreach (var itemDto in dto.Items)
			{
				if (itemDto.Quantity <= 0)
					return BadRequest("Item quantity must be greater than zero.");

				var menuItem = menuItems[itemDto.MenuItemId];
				// Price and name come from the database, never from the browser cart.
				decimal unitPrice = menuItem.basePrice;
				string itemName = menuItem.Name;

				var orderItem = new OrderItem
				{
					MenuItemId = itemDto.MenuItemId,
					ItemName = itemName,
					UnitPrice = unitPrice,
					Quantity = itemDto.Quantity,
					SpecialInstructions = itemDto.SpecialInstructions
				};

				decimal optionsPerUnit = 0m;
				foreach (var optDto in itemDto.Options ?? [])
				{
					var matchingChoices = selectedChoiceRows.Where(choice =>
						choice.ProductOption?.menuItemId == menuItem.Id &&
						string.Equals(choice.ProductOption.Name?.Trim(), optDto.OptionName?.Trim(), StringComparison.OrdinalIgnoreCase) &&
						string.Equals(choice.Name?.Trim(), optDto.ChoiceName?.Trim(), StringComparison.OrdinalIgnoreCase)).ToArray();

					if (matchingChoices.Length != 1)
						return BadRequest(new { message = $"An option selection for {menuItem.Name} is invalid. Refresh the menu and try again." });

					var selectedChoice = matchingChoices[0];
					var option = new OrderItemOption
					{
						OptionName = selectedChoice.ProductOption!.Name ?? "",
						ChoiceName = selectedChoice.Name ?? "",
						AdditionalPrice = selectedChoice.AdditionalPrice
					};
					optionsPerUnit += selectedChoice.AdditionalPrice;
					orderItem.Options.Add(option);
				}

				orderItem.LineTotal = Math.Round((unitPrice + optionsPerUnit) * itemDto.Quantity, 2);
				subtotal += orderItem.LineTotal;
				order.Items.Add(orderItem);
			}

			order.Subtotal = Math.Round(subtotal, 2);
			order.Tax = Math.Round(order.Subtotal * GstRate, 2);
			order.Total = Math.Round(order.Subtotal + order.Tax, 2);

			_context.Orders.Add(order);
			await _context.SaveChangesAsync();
			await transaction.CommitAsync();

			var created = await LoadOrderWithDetails(order.Id);
			return CreatedAtAction(nameof(GetOrderById), new { id = order.Id }, MapToResponseDto(created!));
		}

		[Authorize(AuthenticationSchemes = JwtSchemes.Staff)]
		[Authorize(Policy = AccessPolicies.OrdersRead)]
		[HttpGet]
		public async Task<ActionResult<IEnumerable<OrderResponseDto>>> GetAllOrders([FromQuery] string? status = null)
		{
			var query = _context.Orders
				.Include(o => o.customer)
				.Include(o => o.Items)
					.ThenInclude(i => i.Options)
				.AsQueryable();

			if (!string.IsNullOrWhiteSpace(status))
			{
				query = query.Where(o => o.Status.ToLower() == status.ToLower());
			}

			var orders = await query
				.OrderByDescending(o => o.CreatedAt)
				.ToListAsync();

			return Ok(orders.Select(MapToResponseDto));
		}

		[Authorize(AuthenticationSchemes = JwtSchemes.Staff)]
		[Authorize(Policy = AccessPolicies.OrdersRead)]
		[HttpGet("notifications")]
		public async Task<ActionResult<IEnumerable<OrderNotificationDto>>> GetOrderNotifications()
		{
			var notifications = await _context.Orders
				.AsNoTracking()
				.OrderByDescending(o => o.Id)
				.Take(50)
				.Select(o => new OrderNotificationDto
				{
					OrderId = o.Id,
					OrderNumber = o.OrderNumber,
					CustomerName = o.customer != null ? o.customer.Name : "Customer",
					Total = o.Total,
					CreatedAt = o.CreatedAt
				}).ToListAsync();

			foreach (var notification in notifications)
				notification.CreatedAt = DateTime.SpecifyKind(notification.CreatedAt, DateTimeKind.Utc);

			return Ok(notifications);	
		}

		[HttpGet("customer/{customerId:int}")]
		[Authorize(AuthenticationSchemes = JwtSchemes.Customer)]
		public async Task<ActionResult<IEnumerable<OrderResponseDto>>> GetCustomerOrders(int customerId)
		{
			var signedInCustomerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
			if (!int.TryParse(signedInCustomerId, out var authenticatedCustomerId) ||
				authenticatedCustomerId != customerId)
			{
				return Forbid();
			}

			var orders = await _context.Orders
				.Include(o => o.customer)
				.Include(o => o.Items)
					.ThenInclude(i => i.Options)
				.Where(o => o.CustomerId == customerId)
				.OrderByDescending(o => o.CreatedAt)
				.ToListAsync();

			return Ok(orders.Select(MapToResponseDto));
		}

		[Authorize(AuthenticationSchemes = JwtSchemes.Staff + "," + JwtSchemes.Customer)]
		[HttpGet("{id:int}")]
		public async Task<ActionResult<OrderResponseDto>> GetOrderById(int id)
		{
			// Customer tokens can read only their own order; staff tokens need the
			// explicit orders.read permission even though they use the staff scheme.
			var tokenType = User.FindFirstValue("token_type");
			if (tokenType == "staff" && !User.HasClaim("permission", AccessPermissions.OrdersRead))
				return Forbid();

			var order = await LoadOrderWithDetails(id);
			if (order == null)
				return NotFound($"Order with ID {id} not found.");

			if (tokenType == "customer")
			{
				var signedInCustomerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
				if (!int.TryParse(signedInCustomerId, out var authenticatedCustomerId) ||
					authenticatedCustomerId != order.CustomerId)
				{
					return Forbid();
				}
			}
			else if (tokenType != "staff")
			{
				return Forbid();
			}

			return Ok(MapToResponseDto(order));
		}

		[Authorize(AuthenticationSchemes = JwtSchemes.Staff)]
		[Authorize(Policy = AccessPolicies.OrdersUpdate)]
		[HttpPut("{id:int}/status")]
		public async Task<ActionResult<OrderResponseDto>> UpdateOrderStatus(int id, [FromBody] UpdateOrderStatusDto dto)
		{
			var normalizedStatus = NormalizeStatus(dto.Status);
			if (normalizedStatus == null)
				return BadRequest("Invalid status. Use 'Pending', 'Confirmed', or 'Cancelled'.");

			var order = await LoadOrderWithDetails(id);
			if (order == null)
				return NotFound($"Order with ID {id} not found.");

			order.Status = normalizedStatus;

			if (!string.IsNullOrWhiteSpace(dto.FulfillmentType))
			{
				order.FulfillmentType = dto.FulfillmentType.Trim();
			}

			if (dto.Notes != null)
			{
				order.Notes = dto.Notes;
			}

			await _context.SaveChangesAsync();

			return Ok(MapToResponseDto(order));
		}

		[Authorize(AuthenticationSchemes = JwtSchemes.Staff)]
		[Authorize(Policy = AccessPolicies.OrdersUpdate)]
		[HttpDelete("{id:int}")]
		public async Task<IActionResult> DeleteOrder(int id)
		{
			var order = await _context.Orders
				.Include(o => o.Items)
					.ThenInclude(i => i.Options)
				.FirstOrDefaultAsync(o => o.Id == id);

			if (order == null)
				return NotFound($"Order with ID {id} not found.");

			_context.Orders.Remove(order);
			await _context.SaveChangesAsync();

			return NoContent();
		}

		private async Task<Order?> LoadOrderWithDetails(int id)
		{
			return await _context.Orders
				.Include(o => o.customer)
				.Include(o => o.Items)
					.ThenInclude(i => i.Options)
				.FirstOrDefaultAsync(o => o.Id == id);
		}

		private static OrderResponseDto MapToResponseDto(Order order)
		{
			var customerName = order.customer != null
				? GetCustomerName(order.customer)
				: $"Customer #{order.CustomerId}";

			var address = !string.IsNullOrWhiteSpace(order.DeliveryAddress)
				? order.DeliveryAddress!
				: (order.customer != null ? GetCustomerAddressFallback(order.customer) : "Pickup at store");

			return new OrderResponseDto
			{
				Id = order.Id,
				OrderNumber = order.OrderNumber,
				CustomerId = order.CustomerId,
				CustomerName = customerName,
				Address = address,
				CreatedAt = order.CreatedAt,
				PickupTime = order.PickupTime,
				FulfillmentType = order.FulfillmentType,
				DeliveryInstructions = order.DeliveryInstructions,
				Status = order.Status,
				Subtotal = order.Subtotal,
				Tax = order.Tax,
				Total = order.Total,
				Notes = order.Notes,
				Items = order.Items.Select(i => new OrderItemResponseDto
				{
					Id = i.Id,
					MenuItemId = i.MenuItemId,
					ItemName = i.ItemName,
					UnitPrice = i.UnitPrice,
					Quantity = i.Quantity,
					LineTotal = i.LineTotal,
					SpecialInstructions = i.SpecialInstructions,
					Options = i.Options.Select(opt => new OrderItemOptionResponseDto
					{
						Id = opt.Id,
						OptionName = opt.OptionName,
						ChoiceName = opt.ChoiceName,
						AdditionalPrice = opt.AdditionalPrice
					}).ToList()
				}).ToList()
			};
		}

		private static string? NormalizeStatus(string? rawStatus)
		{
			if (string.IsNullOrWhiteSpace(rawStatus)) return null;

			return rawStatus.Trim().ToLower() switch
			{
				"pending" => "Pending",
				"confirm" or "confirmed" => "Confirmed",
				"cancel" or "cancelled" or "canceled" => "Cancelled",
				_ => AllowedStatuses.FirstOrDefault(s => s.Equals(rawStatus.Trim(), StringComparison.OrdinalIgnoreCase))
			};
		}

		private static string GenerateOrderNumber()
		{
			var randomPart = Random.Shared.Next(1000, 9999);
			return $"WB-{DateTime.UtcNow:yyyyMMdd}-{randomPart}";
		}

		private static string GetCustomerName(Customer customer)
		{
			var fullName = customer.GetType().GetProperty("FullName")?.GetValue(customer)?.ToString()
				?? customer.GetType().GetProperty("Name")?.GetValue(customer)?.ToString();
			return string.IsNullOrWhiteSpace(fullName) ? "Customer" : fullName;
		}

		private static string GetCustomerAddressFallback(Customer customer)
		{
			var addr = customer.GetType().GetProperty("Address")?.GetValue(customer)?.ToString()
				?? customer.GetType().GetProperty("DeliveryAddress")?.GetValue(customer)?.ToString();
			return string.IsNullOrWhiteSpace(addr) ? "" : addr;
		}

		private static string GetMenuItemName(MenuItem menuItem, string? fallbackName)
		{
			var name = menuItem.GetType().GetProperty("Name")?.GetValue(menuItem)?.ToString()
				?? menuItem.GetType().GetProperty("Title")?.GetValue(menuItem)?.ToString();
			return !string.IsNullOrWhiteSpace(name) ? name : (fallbackName ?? "Item");
		}

		private static decimal GetMenuItemPrice(MenuItem menuItem, decimal fallbackPrice)
		{
			var priceProp = menuItem.GetType().GetProperty("Price")
				?? menuItem.GetType().GetProperty("UnitPrice")
				?? menuItem.GetType().GetProperty("BasePrice");

			if (priceProp?.GetValue(menuItem) is decimal d && d > 0)
				return d;

			return fallbackPrice;
		}
	}
}
