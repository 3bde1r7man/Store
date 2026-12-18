using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Store.Data;
using Store.Services;

namespace Store.Controllers;

[Authorize]
public class CartItemsController : Controller
{
	private readonly ApplicationDbContext _context;
	private readonly ShoppingCartService _cart;

	public CartItemsController(ApplicationDbContext context, ShoppingCartService cart)
	{
		_context = context;
		_cart = cart;
	}

	public async Task<IActionResult> Index(CancellationToken cancellationToken)
	{
		var items = await _cart.GetItemsAsync(HttpContext.Session, cancellationToken);
		return View(items);
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> Add(int id, string? returnUrl, CancellationToken cancellationToken)
	{
		if (!await _cart.AddAsync(HttpContext.Session, id, cancellationToken))
		{
			TempData["ErrorMessage"] = "This product is unavailable or the cart quantity limit was reached.";
		}
		else
		{
			TempData["SuccessMessage"] = "Product added to your cart.";
		}

		return !string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl)
			? LocalRedirect(returnUrl)
			: RedirectToAction(nameof(Index));
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	public IActionResult UpdateQuantity(int id, int quantity)
	{
		if (!_cart.SetQuantity(HttpContext.Session, id, quantity))
		{
			TempData["ErrorMessage"] = "Choose a quantity between 1 and 99.";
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
	public async Task<IActionResult> Checkout(CancellationToken cancellationToken)
	{
		await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
		var items = await _cart.GetItemsAsync(HttpContext.Session, cancellationToken);
		if (items.Count == 0)
		{
			TempData["ErrorMessage"] = "Your cart is empty.";
			return RedirectToAction(nameof(Index));
		}

		var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
		var user = userId is null
			? null
			: await _context.Users.FirstOrDefaultAsync(item => item.Id == userId, cancellationToken);
		if (user is null)
		{
			return Challenge();
		}

		var total = items.Sum(item => item.Price * item.Quantity);
		if ((user.Balance ?? 0d) < total)
		{
			TempData["ErrorMessage"] = "Your account balance is insufficient to complete this order.";
			return RedirectToAction(nameof(Index));
		}

		user.Balance = (user.Balance ?? 0d) - total;
		var order = new Models.Order
		{
			Date = DateTime.UtcNow,
			UserId = user.Id,
			Status = "Pending",
			TotalPrice = total,
			OrderProducts = items.Select(item => new Models.OrderProduct
			{
				ProductId = item.Id,
				Quantity = item.Quantity
			}).ToList()
		};

		_context.Orders.Add(order);
		await _context.SaveChangesAsync(cancellationToken);
		await transaction.CommitAsync(cancellationToken);
		_cart.Clear(HttpContext.Session);

		TempData["SuccessMessage"] = "Your order has been placed successfully.";
		return RedirectToAction(nameof(Index));
	}
}
