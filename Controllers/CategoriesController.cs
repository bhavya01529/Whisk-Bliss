using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Whisk_Bliss.Data;
using Whisk_Bliss.DTOs;
using Whisk_Bliss.Models;
using Whisk_Bliss.Services;

namespace Whisk_Bliss.Controllers;

[ApiController]
[Route("api/categories")]
[Authorize(AuthenticationSchemes = JwtSchemes.Staff)]
public sealed class CategoriesController : ControllerBase
{
    private readonly MyDbContext _db;

    public CategoriesController(MyDbContext db)
    {
        _db = db;
    }

    // GET api/categories - all categories for staff CRUD.
    [Authorize(Policy = AccessPolicies.CategoriesRead)]
    [HttpGet]
    public async Task<ActionResult<List<CategoryResponse>>> GetCategories(
        CancellationToken cancellationToken)
    {
        var categories = await _db.Categories
            .AsNoTracking()
            .OrderBy(category => category.sortOrder)
            .ThenBy(category => category.Name)
            .ToListAsync(cancellationToken);

        return Ok(categories.Select(ToResponse).ToList());
    }

    // GET api/categories/active - active choices for the menu item form.
    [Authorize(Policy = AccessPolicies.CategoriesRead)]
    [HttpGet("active")]
    public async Task<ActionResult<List<CategoryResponse>>> GetActiveCategories(
        CancellationToken cancellationToken)
    {
        var categories = await _db.Categories
            .AsNoTracking()
            .Where(category => category.isActive)
            .OrderBy(category => category.sortOrder)
            .ThenBy(category => category.Name)
            .ToListAsync(cancellationToken);

        return Ok(categories.Select(ToResponse).ToList());
    }

    // GET api/categories/5
    [Authorize(Policy = AccessPolicies.CategoriesRead)]
    [HttpGet("{id:int}", Name = "GetCategoryById")]
    public async Task<ActionResult<CategoryResponse>> GetCategory(
        int id,
        CancellationToken cancellationToken)
    {
        var category = await _db.Categories
            .AsNoTracking()
            .FirstOrDefaultAsync(category => category.Id == id, cancellationToken);

        return category is null ? NotFound() : Ok(ToResponse(category));
    }

    // POST api/categories
    [Authorize(Policy = AccessPolicies.CategoriesManage)]
    [HttpPost]
    public async Task<ActionResult<CategoryResponse>> CreateCategory(
        [FromBody] CategoryWriteRequest request,
        CancellationToken cancellationToken)
    {
        var name = request.Name.Trim();
        var alreadyExists = await _db.Categories
            .AnyAsync(category => category.Name != null && category.Name.ToLower() == name.ToLower(), cancellationToken);

        if (alreadyExists)
        {
            return Conflict(new { message = "A category with this name already exists." });
        }

        var category = new Category
        {
            Name = name,
            Description = request.Description?.Trim(),
            sortOrder = request.SortOrder,
            isActive = request.IsActive
        };

        _db.Categories.Add(category);
        await _db.SaveChangesAsync(cancellationToken);

        return CreatedAtRoute(
            "GetCategoryById",
            new { id = category.Id },
            ToResponse(category));
    }

    // PUT api/categories/5
    [Authorize(Policy = AccessPolicies.CategoriesManage)]
    [HttpPut("{id:int}")]
    public async Task<ActionResult<CategoryResponse>> UpdateCategory(
        int id,
        [FromBody] CategoryWriteRequest request,
        CancellationToken cancellationToken)
    {
        var category = await _db.Categories
            .FirstOrDefaultAsync(category => category.Id == id, cancellationToken);

        if (category is null)
        {
            return NotFound();
        }

        var name = request.Name.Trim();
        var duplicateName = await _db.Categories
            .AnyAsync(other => other.Id != id && other.Name != null && other.Name.ToLower() == name.ToLower(), cancellationToken);

        if (duplicateName)
        {
            return Conflict(new { message = "A category with this name already exists." });
        }

        category.Name = name;
        category.Description = request.Description?.Trim();
        category.sortOrder = request.SortOrder;
        category.isActive = request.IsActive;

        // Keep the copied category name on menu items in sync when a category is renamed.
        var menuItems = await _db.MenuItems
            .Where(item => item.categoryId == id)
            .ToListAsync(cancellationToken);

        foreach (var item in menuItems)
        {
            item.CategoryName = name;
        }

        await _db.SaveChangesAsync(cancellationToken);
        return Ok(ToResponse(category));
    }

    // DELETE api/categories/5 - block deletion while menu items use the category.
    [Authorize(Policy = AccessPolicies.CategoriesManage)]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteCategory(
        int id,
        CancellationToken cancellationToken)
    {
        var category = await _db.Categories
            .FirstOrDefaultAsync(category => category.Id == id, cancellationToken);

        if (category is null)
        {
            return NotFound();
        }

        var hasMenuItems = await _db.MenuItems
            .AnyAsync(item => item.categoryId == id, cancellationToken);

        if (hasMenuItems)
        {
            return Conflict(new
            {
                message = "This category has menu items. Move or delete those items before deleting the category."
            });
        }

        _db.Categories.Remove(category);
        await _db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private static CategoryResponse ToResponse(Category category) => new()
    {
        Id = category.Id,
        Name = category.Name ?? "",
        Description = category.Description,
        SortOrder = category.sortOrder,
        IsActive = category.isActive
    };
}
