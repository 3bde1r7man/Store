
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Store.Data;
using Store.Models;
using Store.Services;
using Store.Settings;

namespace Store.Controllers;

[Authorize]
public class CartItemsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly ShoppingCartService _cart;
    private readonly PaymentSettings _paymentSettings;

    public CartItemsController(
        ApplicationDbContext context,
        ShoppingCartService cart,
        IOptions<PaymentSettings> paymentSettings)
    {
        _context = context;
        _cart = cart;
        _paymentSettings = paymentSettings.Value;
    }

    public async Task<IActionResult> Index(
        CancellationToken cancellationToken)
    {
        ViewBag.CashOnDeliveryEnabled =
            _paymentSettings.CashOnDeliveryEnabled;

        ViewBag.CreditCardEnabled =
            _paymentSettings.CreditCardEnabled;

        var items = await _cart.GetItemsAsync(
            HttpContext.Session, cancellationToken);

        return View(items);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(
        int id,
        string? returnUrl,
        CancellationToken cancellationToken)
    {
        if (!await _cart.AddAsync(
            HttpContext.Session, id, cancellationToken))
        {
            TempData["ErrorMessage"] =
                "This product is unavailable or the cart quantity limit was reached.";
        }
        else
        {
            TempData["SuccessMessage"] =
                "Product added to your cart.";
        }

        return !string.IsNullOrWhiteSpace(returnUrl) &&
               Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl)
            : RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult UpdateQuantity(int id, int quantity)
    {
        if (!_cart.SetQuantity(
            HttpContext.Session, id, quantity))
        {
            TempData["ErrorMessage"] =
                "Choose a quantity between 1 and 99.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Remove(int id)
    {
        _cart.Remove(HttpContext.Session, id);

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Checkout(
        PaymentMethod paymentMethod,
        CancellationToken cancellationToken)
    {
        if (!Enum.IsDefined(typeof(PaymentMethod), paymentMethod))
        {
            TempData["ErrorMessage"] =
                "Invalid payment method.";

            return RedirectToAction(nameof(Index));
        }

        var paymentEnabled = paymentMethod switch
        {
            PaymentMethod.CashOnDelivery =>
                _paymentSettings.CashOnDeliveryEnabled,

            PaymentMethod.CreditCard =>
                _paymentSettings.CreditCardEnabled,

            _ => false
        };

        if (!paymentEnabled)
        {
            TempData["ErrorMessage"] =
                "This payment method is currently unavailable.";

            return RedirectToAction(nameof(Index));
        }

        var items = await _cart.GetItemsAsync(
            HttpContext.Session, cancellationToken);

        if (items.Count == 0)
        {
            TempData["ErrorMessage"] = "Your cart is empty.";

            return RedirectToAction(nameof(Index));
        }

        var userId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (userId is null)
            return Challenge();

        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                cancellationToken);

        var userExists = await _context.Users.AnyAsync(
            user => user.Id == userId,
            cancellationToken);

        if (!userExists)
            return Challenge();

        var total = items.Sum(
            item => item.Price * item.Quantity);

        var order = new Order
        {
            Date = DateTime.UtcNow,
            UserId = userId,
            Status = "Pending",
            TotalPrice = total,
            PaymentMethod = paymentMethod,

            OrderProducts = items.Select(item =>
                new OrderProduct
                {
                    ProductId = item.Id,
                    Quantity = item.Quantity
                }).ToList()
        };

        _context.Orders.Add(order);

        await _context.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        _cart.Clear(HttpContext.Session);

        TempData["SuccessMessage"] =
            "Your order has been placed successfully.";

        return RedirectToAction(
            "Details", "Orders", new { id = order.Id });
    }
}
