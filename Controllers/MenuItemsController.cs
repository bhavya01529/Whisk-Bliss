using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Whisk_Bliss.Data;
using Whisk_Bliss.DTOs;
using Whisk_Bliss.Models;
using Whisk_Bliss.Services;

namespace Whisk_Bliss.Controllers;

[ApiController]
[Route("api/menu-items")]
public class MenuItemsController : ControllerBase
{
    private readonly MyDbContext _db;
	//private static readonly TimeZoneInfo IndiaTimeZone = TimeZoneInfo.FindSystemTimeZoneById(OperatingSystem.IsWindows() ? "India Standard Time" : "Aisa/Kolkata");
	// private static DateTime InidaNow() => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, IndiaTimeZone);

	private static readonly TimeZoneInfo IndiaTimeZone =
	TimeZoneInfo.FindSystemTimeZoneById(
		OperatingSystem.IsWindows() ? "India Standard Time" : "Asia/Kolkata");

	private static DateTime IndiaNow() =>
		TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, IndiaTimeZone);

	public MenuItemsController(MyDbContext db)
    {
        _db = db;
    }

    // Customer menu: authenticated customers can view active items, including unavailable ones.
    // GET api/menu-items
    [Authorize(AuthenticationSchemes = JwtSchemes.Customer)]
    [HttpGet]
    public async Task<ActionResult<List<MenuItemResponse>>> GetMenuItems(
        [FromQuery] int? categoryId,
        CancellationToken cancellationToken)
    {
        if (categoryId is <= 0)
        {
            return BadRequest(new { message = "Category ID must be greater than zero." });
        }

        var items = await ResponseQuery(customerMenu: true, categoryId: categoryId)
            .OrderBy(item => item.CategoryName)
            .ThenBy(item => item.Name)
            .ToListAsync(cancellationToken);

        return Ok(items);
    }

    // Customer menu: one currently orderable item.
    // GET api/menu-items/5
    [Authorize(AuthenticationSchemes = JwtSchemes.Customer)]
    [HttpGet("{id:int}")]
    public async Task<ActionResult<MenuItemResponse>> GetMenuItem(
        int id,
        CancellationToken cancellationToken)
    {
        // Include availability so product details can explain why an item
        // cannot currently be purchased.
        var item = await ResponseQuery(customerMenu: true)
            .Where(menuItem => menuItem.Id == id)
            .FirstOrDefaultAsync(cancellationToken);

        return item is null ? NotFound() : Ok(item);
    }

    // GET api/menu-items/all
    // Includes unavailable and inactive items.
    [Authorize(AuthenticationSchemes = JwtSchemes.Staff)]
    [Authorize(Policy = AccessPolicies.MenuRead)]
    [HttpGet("all")]
    public async Task<ActionResult<List<MenuItemResponse>>> GetAllMenuItems(
        CancellationToken cancellationToken)
    {
        var items = await ResponseQuery()
            .OrderBy(item => item.CategoryName)
            .ThenBy(item => item.Name)
            .ToListAsync(cancellationToken);

        return Ok(items);
    }

    // GET api/menu-items/all/5
    [Authorize(AuthenticationSchemes = JwtSchemes.Staff)]
    [Authorize(Policy = AccessPolicies.MenuRead)]
    [HttpGet("all/{id:int}", Name = "GetMenuItemByIdForCrud")]
    public async Task<ActionResult<MenuItemResponse>> GetMenuItemByIdForCrud(
        int id,
        CancellationToken cancellationToken)
    {
        var item = await ResponseQuery()
            .FirstOrDefaultAsync(menuItem => menuItem.Id == id, cancellationToken);

        return item is null ? NotFound() : Ok(item);
    }

    // POST api/menu-items
    [Authorize(AuthenticationSchemes = JwtSchemes.Staff)]
    [Authorize(Policy = AccessPolicies.MenuManage)]
    [HttpPost]
    public async Task<ActionResult<MenuItemResponse>> CreateMenuItem(
        [FromBody] MenuItemWriteRequest request,
        CancellationToken cancellationToken)
    {
        //var categoryExists = await _db.Categories
        //    .AnyAsync(category => category.Id == request.CategoryId, cancellationToken);

        var category = await _db.Categories.FirstOrDefaultAsync(category => category.Id == request.CategoryId, cancellationToken);

        if (category is null)
        {
            return BadRequest(new { message = "The selected category does not exist." });
        }

        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return BadRequest(new { message = "Product name is required." });
        }

        var now = IndiaNow();
        var item = new MenuItem
        {
            categoryId = request.CategoryId,
            CategoryName = category.Name,
            Name = request.Name.Trim(),
            Description = request.Description?.Trim(),
            basePrice = request.BasePrice,
            ImageUrl = request.ImageUrl?.Trim(),
            isAvailable = request.IsAvailable,
            isActive = request.IsActive,
            CreatedAt = now,
            UpdatedAt = null
        };

        _db.MenuItems.Add(item);
        await _db.SaveChangesAsync(cancellationToken);

        var response = await ResponseQuery()
            .FirstAsync(menuItem => menuItem.Id == item.Id, cancellationToken);

        return CreatedAtRoute(
            "GetMenuItemByIdForCrud",
            new { id = item.Id },
            response);
    }

    // PUT api/menu-items/5
    [Authorize(AuthenticationSchemes = JwtSchemes.Staff)]
    [Authorize(Policy = AccessPolicies.MenuManage)]
    [HttpPut("{id:int}")]
    public async Task<ActionResult<MenuItemResponse>> UpdateMenuItem(
        int id,
        [FromBody] MenuItemWriteRequest request,
        CancellationToken cancellationToken)
    {
        var item = await _db.MenuItems
            .FirstOrDefaultAsync(menuItem => menuItem.Id == id, cancellationToken);

        if (item is null)
        {
            return NotFound();
        }

        // var categoryExists = await _db.Categories
        //   .AnyAsync(category => category.Id == request.CategoryId, cancellationToken);

        var category = await _db.Categories.FirstOrDefaultAsync(category => category.Id == request.CategoryId, cancellationToken);


        if (category is null)
        {
            return BadRequest(new { message = "The selected category does not exist." });
        }

        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return BadRequest(new { message = "Product name is required." });
        }

        item.categoryId = request.CategoryId;
        item.CategoryName = category.Name;
        item.Name = request.Name.Trim();
        item.Description = request.Description?.Trim();
        item.basePrice = request.BasePrice;
        item.ImageUrl = request.ImageUrl?.Trim();
        item.isAvailable = request.IsAvailable;
        item.isActive = request.IsActive;
        item.UpdatedAt = IndiaNow();

        await _db.SaveChangesAsync(cancellationToken);

        var response = await ResponseQuery()
            .FirstAsync(menuItem => menuItem.Id == item.Id, cancellationToken);

        return Ok(response);
    }

    // Deactivate products referenced by order history; permanently remove only
    // products that have never been ordered.
    // DELETE api/menu-items/5
    [Authorize(AuthenticationSchemes = JwtSchemes.Staff)]
    [Authorize(Policy = AccessPolicies.MenuManage)]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteMenuItem(
        int id,
        CancellationToken cancellationToken)
    {
        var item = await _db.MenuItems
            .FirstOrDefaultAsync(menuItem => menuItem.Id == id, cancellationToken);

        if (item is null)
        {
            return NotFound(new { message = "Product not found." });
        }

        var isUsedInOrders = await _db.OrderItems.AnyAsync(orderItem => orderItem.MenuItemId == id, cancellationToken);

        if (isUsedInOrders)
        {
            item.isActive = false;
            item.isAvailable = false;
            item.UpdatedAt = IndiaNow();
            await _db.SaveChangesAsync(cancellationToken);

            return Ok(new
            {
                message = "Product was deactivated because it is part of order history.",
                deactivated = true
            });
        }

        _db.MenuItems.Remove(item);
        await _db.SaveChangesAsync(cancellationToken);

        return Ok(new { message = "Product was deleted.", deactivated = false });
    }

    private IQueryable<MenuItemResponse> ResponseQuery(
        bool availableOnly = false,
        int? categoryId = null,
        bool customerMenu = false)
    {
        var query = _db.MenuItems.AsNoTracking().AsQueryable();

        if (availableOnly || customerMenu)
        {
            query = query.Where(item => item.isActive &&
                                        item.category != null &&
                                        item.category.isActive);
        }

        if (availableOnly)
        {
            query = query.Where(item => item.isAvailable);
        }

        if (categoryId.HasValue)
        {
            query = query.Where(item => item.categoryId == categoryId.Value);
        }

        return query.Select(item => new MenuItemResponse
        {
            Id = item.Id,
            CategoryId = item.categoryId,
            CategoryName = item.category != null
                ? item.category.Name
                : null,
            Name = item.Name,
            Description = item.Description,
            BasePrice = item.basePrice,
            ImageUrl = item.ImageUrl,
            IsAvailable = item.isAvailable,
            IsActive = item.isActive,
            CreatedAt = item.CreatedAt,
            UpdatedAt = item.UpdatedAt
        });
    }

    
}
