namespace Store.Models;

public sealed class CartItem
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public double Price { get; init; }
    public int Quantity { get; init; }
    public double LineTotal => Price * Quantity;
}
