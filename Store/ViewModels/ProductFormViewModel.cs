using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Store.Models;

namespace Store.ViewModels;

public sealed class ProductFormViewModel
{
    public int Id { get; set; }

    [Required, StringLength(120)]
    public string? Name { get; set; }

    [Required, Range(0.01, 1_000_000)]
    public double? Price { get; set; }

    [StringLength(2000)]
    public string? Description { get; set; }

    [Required]
    public int? CategoryId { get; set; }

    public List<IFormFile> Images { get; set; } = new();

    public List<int> ImagesToRemove { get; set; } = new();

    [ValidateNever]
    public List<ProductImage> ExistingImages { get; set; } = new();

    // Legacy image support.
    public string? ImageUrl { get; set; }

    public bool RemoveLegacyImage { get; set; }
}
