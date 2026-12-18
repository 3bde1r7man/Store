using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Store.Data;
using Store.Models;
using Store.Services;
using Store.ViewModels;

namespace Store.Controllers;

public class ProductsController : Controller
{
	private readonly ApplicationDbContext _context;
	private readonly ProductImageService _productImages;

	public ProductsController(ApplicationDbContext context, ProductImageService productImages)
	{
		_context = context;
		_productImages = productImages;
	}

	public async Task<IActionResult> Index(CancellationToken cancellationToken)
	{
		var products = await _context.Products.AsNoTracking()
			.Include(product => product.Category)
			.OrderBy(product => product.Name)
			.ToListAsync(cancellationToken);
		return View(products);
	}

	public async Task<IActionResult> Details(int? id, CancellationToken cancellationToken)
	{
		if (id is null)
		{
			return NotFound();
		}

		var product = await _context.Products.AsNoTracking()
			.Include(item => item.Category)
			.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
		return product is null ? NotFound() : View(product);
	}

	[Authorize(Roles = "Admin")]
	public async Task<IActionResult> Create(CancellationToken cancellationToken)
	{
		await LoadCategoriesAsync(null, cancellationToken);
		return View();
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	[Authorize(Roles = "Admin")]
	[RequestSizeLimit(ProductImageService.MaximumRequestSize)]
	[RequestFormLimits(MultipartBodyLengthLimit = ProductImageService.MaximumRequestSize)]
	public async Task<IActionResult> Create(ProductFormViewModel input, CancellationToken cancellationToken)
	{
		if (input.CategoryId is int categoryId
			&& !await _context.Categories.AnyAsync(category => category.Id == categoryId, cancellationToken))
		{
			ModelState.AddModelError(nameof(input.CategoryId), "Select an existing category.");
		}

		if (input.Image is null)
		{
			ModelState.AddModelError(nameof(input.Image), "Choose a product image.");
		}
		else if (!await _productImages.IsValidAsync(input.Image, cancellationToken))
		{
			ModelState.AddModelError(nameof(input.Image), "Upload a valid JPEG, PNG, or WebP image smaller than 25 MB.");
		}

		if (!ModelState.IsValid)
		{
			await LoadCategoriesAsync(input.CategoryId, cancellationToken);
			return View(input);
		}

		var product = new Product
		{
			Name = input.Name,
			Price = input.Price,
			Description = input.Description,
			CategoryId = input.CategoryId,
			ImageUrl = await _productImages.SaveAsync(input.Image!, cancellationToken)
		};
		_context.Products.Add(product);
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

		var product = await _context.Products.AsNoTracking().FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
		if (product is null)
		{
			return NotFound();
		}

		await LoadCategoriesAsync(product.CategoryId, cancellationToken);
		return View(new ProductFormViewModel
		{
			Id = product.Id,
			Name = product.Name,
			Price = product.Price,
			Description = product.Description,
			CategoryId = product.CategoryId,
			ImageUrl = product.ImageUrl
		});
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	[Authorize(Roles = "Admin")]
	[RequestSizeLimit(ProductImageService.MaximumRequestSize)]
	[RequestFormLimits(MultipartBodyLengthLimit = ProductImageService.MaximumRequestSize)]
	public async Task<IActionResult> Edit(int id, ProductFormViewModel input, CancellationToken cancellationToken)
	{
		if (id != input.Id)
		{
			return NotFound();
		}

		var product = await _context.Products.FindAsync([id], cancellationToken);
		if (product is null)
		{
			return NotFound();
		}

		if (input.CategoryId is int categoryId
			&& !await _context.Categories.AnyAsync(category => category.Id == categoryId, cancellationToken))
		{
			ModelState.AddModelError(nameof(input.CategoryId), "Select an existing category.");
		}
		if (input.Image is not null && !await _productImages.IsValidAsync(input.Image, cancellationToken))
		{
			ModelState.AddModelError(nameof(input.Image), "Upload a valid JPEG, PNG, or WebP image smaller than 25 MB.");
		}

		if (!ModelState.IsValid)
		{
			input.ImageUrl = product.ImageUrl;
			await LoadCategoriesAsync(input.CategoryId, cancellationToken);
			return View(input);
		}

		var previousImageUrl = product.ImageUrl;
		product.Name = input.Name;
		product.Price = input.Price;
		product.Description = input.Description;
		product.CategoryId = input.CategoryId;
		if (input.Image is not null)
		{
			product.ImageUrl = await _productImages.SaveAsync(input.Image, cancellationToken);
		}
		else if (input.RemoveImage)
		{
			product.ImageUrl = null;
		}

		await _context.SaveChangesAsync(cancellationToken);
		if (previousImageUrl != product.ImageUrl)
		{
			_productImages.Delete(previousImageUrl);
		}
		return RedirectToAction(nameof(Index));
	}

	[Authorize(Roles = "Admin")]
	public async Task<IActionResult> Delete(int? id, CancellationToken cancellationToken)
	{
		if (id is null)
		{
			return NotFound();
		}

		var product = await _context.Products.AsNoTracking()
			.Include(item => item.Category)
			.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
		return product is null ? NotFound() : View(product);
	}

	[HttpPost, ActionName("Delete")]
	[ValidateAntiForgeryToken]
	[Authorize(Roles = "Admin")]
	public async Task<IActionResult> DeleteConfirmed(int id, CancellationToken cancellationToken)
	{
		var product = await _context.Products.FindAsync([id], cancellationToken);
		if (product is null)
		{
			return NotFound();
		}

		var imageUrl = product.ImageUrl;
		_context.Products.Remove(product);
		await _context.SaveChangesAsync(cancellationToken);
		_productImages.Delete(imageUrl);
		return RedirectToAction(nameof(Index));
	}

	public async Task<IActionResult> CategoryProducts(int id, CancellationToken cancellationToken)
	{
		var category = await _context.Categories.AsNoTracking()
			.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
		if (category is null)
		{
			return NotFound();
		}

		ViewBag.CategoryName = category.Name;
		var products = await _context.Products.AsNoTracking()
			.Where(product => product.CategoryId == id)
			.OrderBy(product => product.Name)
			.ToListAsync(cancellationToken);
		return View(products);
	}

	private async Task LoadCategoriesAsync(int? selectedCategoryId, CancellationToken cancellationToken)
	{
		var categories = await _context.Categories.AsNoTracking()
			.OrderBy(category => category.Name)
			.ToListAsync(cancellationToken);
		ViewData["CategoryId"] = new SelectList(categories, "Id", "Name", selectedCategoryId);
	}
}
