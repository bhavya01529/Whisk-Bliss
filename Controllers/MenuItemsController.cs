using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Whisk_Bliss.Data;
using Whisk_Bliss.DTOs;
using Whisk_Bliss.Models;

namespace Whisk_Bliss.Controllers;

[ApiController]
[Route("api/menu-items")]
public class MenuItemsController : ControllerBase
{
    private readonly MyDbContext _db;

    public MenuItemsController(MyDbContext db)
    {
        _db = db;
    }

    // Public customer menu: only items that are active, available, and in an active category.
    // GET api/menu-items
    [HttpGet]
    public async Task<ActionResult<List<MenuItemResponse>>> GetMenuItems(
        CancellationToken cancellationToken)
    {
        var items = await ResponseQuery()
            .Where(item => item.IsActive &&
                           item.IsAvailable &&
                           item.CategoryName != null)
            .OrderBy(item => item.CategoryName)
            .ThenBy(item => item.Name)
            .ToListAsync(cancellationToken);

        return Ok(items);
    }

    // Public customer menu: one currently orderable item.
    // GET api/menu-items/5
    [HttpGet("{id:int}")]
    public async Task<ActionResult<MenuItemResponse>> GetMenuItem(
        int id,
        CancellationToken cancellationToken)
    {
        var item = await ResponseQuery()
            .Where(menuItem => menuItem.Id == id &&
                               menuItem.IsActive &&
                               menuItem.IsAvailable &&
                               menuItem.CategoryName != null)
            .FirstOrDefaultAsync(cancellationToken);

        return item is null ? NotFound() : Ok(item);
    }

    // GET api/menu-items/all
    // Includes unavailable and inactive items.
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
    [HttpPost]
    public async Task<ActionResult<MenuItemResponse>> CreateMenuItem(
        [FromBody] MenuItemWriteRequest request,
        CancellationToken cancellationToken)
    {
        var categoryExists = await _db.Categories
            .AnyAsync(category => category.Id == request.CategoryId, cancellationToken);

        if (!categoryExists)
        {
            return BadRequest(new { message = "The selected category does not exist." });
        }

        var now = DateTime.UtcNow;
        var item = new MenuItem
        {
            categoryId = request.CategoryId,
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

        var categoryExists = await _db.Categories
            .AnyAsync(category => category.Id == request.CategoryId, cancellationToken);

        if (!categoryExists)
        {
            return BadRequest(new { message = "The selected category does not exist." });
        }

        item.categoryId = request.CategoryId;
        item.Name = request.Name.Trim();
        item.Description = request.Description?.Trim();
        item.basePrice = request.BasePrice;
        item.ImageUrl = request.ImageUrl?.Trim();
        item.isAvailable = request.IsAvailable;
        item.isActive = request.IsActive;
        item.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);

        var response = await ResponseQuery()
            .FirstAsync(menuItem => menuItem.Id == item.Id, cancellationToken);

        return Ok(response);
    }

    // Logical delete: keep old order records and hide the item from customers.
    // DELETE api/menu-items/5
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteMenuItem(
        int id,
        CancellationToken cancellationToken)
    {
        var item = await _db.MenuItems
            .FirstOrDefaultAsync(menuItem => menuItem.Id == id, cancellationToken);

        if (item is null)
        {
            return NotFound();
        }

        // Keep the database row so previous OrderItems can still refer to it.
        item.isActive = false;
        item.isAvailable = false;
        item.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private IQueryable<MenuItemResponse> ResponseQuery()
    {
        return _db.MenuItems.AsNoTracking().Select(item => new MenuItemResponse
        {
            Id = item.Id,
            CategoryId = item.categoryId,
            CategoryName = item.category != null && item.category.isActive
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
