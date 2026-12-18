
namespace Store.Models;

public class Order
{
    public int Id { get; set; }

    public string? UserId { get; set; }

    public User? User { get; set; }

    public DateTime Date { get; set; }

    public List<OrderProduct> OrderProducts { get; set; } = new();

    public string? Status { get; set; }

    public double? TotalPrice { get; set; }

    public PaymentMethod PaymentMethod { get; set; }
}
