using System.ComponentModel.DataAnnotations;

namespace Whisk_Bliss.DTOs;

public sealed class MenuItemWriteRequest
{
    [Range(1, int.MaxValue)]
    public int CategoryId { get; set; }
    public string? CategoryName { get; set; }
    [Required]
    [StringLength(120, MinimumLength = 2)]
    public string Name { get; set; } = "";

    [StringLength(1000)]
    public string? Description { get; set; }

    [Range(typeof(decimal), "0.01", "999999.99")]
    public decimal BasePrice { get; set; }

    [StringLength(2048)]
    public string? ImageUrl { get; set; }

    public bool IsAvailable { get; set; } = true;
    public bool IsActive { get; set; } = true;
}

public sealed class MenuItemResponse
{
    public int Id { get; set; }
    public int CategoryId { get; set; }
    public string? CategoryName { get; set; }
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public decimal BasePrice { get; set; }
    public string? ImageUrl { get; set; }
    public bool IsAvailable { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
