using System.ComponentModel.DataAnnotations;

namespace Store.ViewModels;

public sealed class ProductFormViewModel
{
    public int Id { get; set; }

    [Required, StringLength(120)]
    public string? Name { get; set; }

    [Required, Range(0.01, double.MaxValue)]
    public double? Price { get; set; }

    [StringLength(2000)]
    public string? Description { get; set; }

    [Required]
    public int? CategoryId { get; set; }

    public IFormFile? Image { get; set; }
    public string? ImageUrl { get; set; }
    public bool RemoveImage { get; set; }
}
