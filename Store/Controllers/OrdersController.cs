using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Store.Data;
using Store.Models;
using Store.ViewModels;

namespace Store.Controllers;

[Authorize]
public class OrdersController : Controller
{
    private static readonly string[] EditableStatuses = ["Pending", "Shipped", "Delivered"];
    private readonly ApplicationDbContext _context;

    public OrdersController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null)
        {
            return Challenge();
        }

        var orders = await _context.Orders.AsNoTracking()
            .Include(order => order.User)
            .Where(order => order.UserId == userId)
            .OrderByDescending(order => order.Date)
            .ToListAsync(cancellationToken);
        return View(orders);
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> AllOrders(CancellationToken cancellationToken)
    {
        var orders = await _context.Orders.AsNoTracking()
            .Include(order => order.User)
            .OrderByDescending(order => order.Date)
            .ToListAsync(cancellationToken);
        return View(orders);
    }

    public async Task<IActionResult> Details(int? id, CancellationToken cancellationToken)
    {
        if (id is null)
        {
            return NotFound();
        }

        var isAdmin = User.IsInRole("Admin");
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var order = await _context.Orders.AsNoTracking()
            .Include(item => item.User)
            .Include(item => item.OrderProducts)
                .ThenInclude(orderProduct => orderProduct.Product)
            .FirstOrDefaultAsync(item => item.Id == id && (isAdmin || item.UserId == userId), cancellationToken);
        if (order is null)
        {
            return NotFound();
        }

        return View(new OrderDetailsViewModel { Order = order, OrderProducts = order.OrderProducts });
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(int? id, CancellationToken cancellationToken)
    {
        if (id is null)
        {
            return NotFound();
        }

        var order = await _context.Orders.AsNoTracking()
            .Include(item => item.User)
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        return order is null ? NotFound() : View(order);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(int id, string status, CancellationToken cancellationToken)
    {
        if (!EditableStatuses.Contains(status, StringComparer.Ordinal))
        {
            ModelState.AddModelError(nameof(status), "Select a valid order status.");
        }

        var order = await _context.Orders.FindAsync([id], cancellationToken);
        if (order is null)
        {
            return NotFound();
        }
        if (!ModelState.IsValid)
        {
            order.Status = status;
            order.User = await _context.Users.FindAsync([order.UserId], cancellationToken);
            return View(order);
        }

        order.Status = status;
        await _context.SaveChangesAsync(cancellationToken);
        return RedirectToAction(nameof(AllOrders));
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int? id, CancellationToken cancellationToken)
    {
        if (id is null)
        {
            return NotFound();
        }

        var order = await _context.Orders.AsNoTracking()
            .Include(item => item.User)
            .Include(item => item.OrderProducts)
                .ThenInclude(orderProduct => orderProduct.Product)
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (order is null)
        {
            return NotFound();
        }

        return View(new OrderDeleteViewModel { Order = order, OrderProducts = order.OrderProducts });
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteConfirmed(int id, CancellationToken cancellationToken)
    {
        var order = await _context.Orders.FindAsync([id], cancellationToken);
        if (order is null)
        {
            return NotFound();
        }

        _context.Orders.Remove(order);
        await _context.SaveChangesAsync(cancellationToken);
        return RedirectToAction(nameof(AllOrders));
    }
}
