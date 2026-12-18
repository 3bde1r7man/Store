using Store.Models;

namespace Store.ViewModels;

public sealed class HomeViewModel
{
    public IReadOnlyList<Category> Categories { get; init; } = Array.Empty<Category>();
    public IReadOnlyList<Product> FeaturedProducts { get; init; } = Array.Empty<Product>();
}
