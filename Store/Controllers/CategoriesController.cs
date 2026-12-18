using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Store.Data;
using Store.Models;
using Store.ViewModels;

namespace Store.Controllers;

public class CategoriesController : Controller
{
    private readonly ApplicationDbContext _context;

    public CategoriesController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var categories = await _context.Categories.AsNoTracking()
            .OrderBy(category => category.Name)
            .ToListAsync(cancellationToken);
        return View(categories);
    }

    public async Task<IActionResult> Details(int? id, CancellationToken cancellationToken)
    {
        if (id is null)
        {
            return NotFound();
        }

        var category = await _context.Categories.AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        return category is null ? NotFound() : View(category);
    }

    [Authorize(Roles = "Admin")]
    public IActionResult Create() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create(CategoryFormViewModel input, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(input);
        }

        _context.Categories.Add(new Category { Name = input.Name, Description = input.Description });
        await _context.SaveChangesAsync(cancellationToken);
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(int? id, CancellationToken cancellationToken)
    {
        if (id is null)
        {
            return NotFound();
        }

        var category = await _context.Categories.AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        return category is null
            ? NotFound()
            : View(new CategoryFormViewModel { Id = category.Id, Name = category.Name, Description = category.Description });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(int id, CategoryFormViewModel input, CancellationToken cancellationToken)
    {
        if (id != input.Id)
        {
            return NotFound();
        }
        if (!ModelState.IsValid)
        {
            return View(input);
        }

        var category = await _context.Categories.FindAsync([id], cancellationToken);
        if (category is null)
        {
            return NotFound();
        }

        category.Name = input.Name;
        category.Description = input.Description;
        await _context.SaveChangesAsync(cancellationToken);
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int? id, CancellationToken cancellationToken)
    {
        if (id is null)
        {
            return NotFound();
        }

        var category = await _context.Categories.AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        return category is null ? NotFound() : View(category);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteConfirmed(int id, CancellationToken cancellationToken)
    {
        var category = await _context.Categories.FindAsync([id], cancellationToken);
        if (category is null)
        {
            return NotFound();
        }
        if (await _context.Products.AnyAsync(product => product.CategoryId == id, cancellationToken))
        {
            TempData["ErrorMessage"] = "Move or remove this category's products before deleting it.";
            return RedirectToAction(nameof(Index));
        }

        _context.Categories.Remove(category);
        await _context.SaveChangesAsync(cancellationToken);
        return RedirectToAction(nameof(Index));
    }
}
