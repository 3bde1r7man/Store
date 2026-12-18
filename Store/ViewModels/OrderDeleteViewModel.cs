using Store.Models;

namespace Store.ViewModels;

public sealed class OrderDeleteViewModel
{
    public required Order Order { get; init; }
    public IReadOnlyList<OrderProduct> OrderProducts { get; init; } = Array.Empty<OrderProduct>();
}
