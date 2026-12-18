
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

    public ProductsController(
        ApplicationDbContext context,
        ProductImageService productImages)
    {
        _context = context;
        _productImages = productImages;
    }

    public async Task<IActionResult> Index(
        CancellationToken cancellationToken)
    {
        var products = await _context.Products
            .AsNoTracking()
            .Include(product => product.Category)
            .Include(product => product.Images)
            .OrderBy(product => product.Name)
            .ToListAsync(cancellationToken);

        return View(products);
    }

    public async Task<IActionResult> Details(
        int? id,
        CancellationToken cancellationToken)
    {
        if (id is null)
            return NotFound();

        var product = await _context.Products
            .AsNoTracking()
            .Include(item => item.Category)
            .Include(item => item.Images)
            .FirstOrDefaultAsync(
                item => item.Id == id,
                cancellationToken);

        return product is null ? NotFound() : View(product);
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create(
        CancellationToken cancellationToken)
    {
        await LoadCategoriesAsync(null, cancellationToken);
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    [RequestSizeLimit(ProductImageService.MaximumRequestSize)]
    [RequestFormLimits(
        MultipartBodyLengthLimit =
            ProductImageService.MaximumRequestSize)]
    public async Task<IActionResult> Create(
        ProductFormViewModel input,
        CancellationToken cancellationToken)
    {
        await ValidateCategoryAsync(
            input.CategoryId, cancellationToken);

        var images = input.Images
            .Where(image => image.Length > 0)
            .ToList();

        if (images.Count == 0)
        {
            ModelState.AddModelError(
                nameof(input.Images),
                "Upload at least one product image.");
        }

        if (images.Count > ProductImageService.MaximumImagesPerProduct)
        {
            ModelState.AddModelError(
                nameof(input.Images),
                "You can upload a maximum of 10 images.");
        }

        if (!await _productImages.AreValidAsync(
            images, cancellationToken))
        {
            ModelState.AddModelError(
                nameof(input.Images),
                "One or more images are invalid. Use JPEG, PNG, or WebP images smaller than 25 MB.");
        }

        if (!ModelState.IsValid)
        {
            await LoadCategoriesAsync(
                input.CategoryId, cancellationToken);

            return View(input);
        }

        var savedImages = await _productImages.SaveManyAsync(
            images, cancellationToken);

        var product = new Product
        {
            Name = input.Name,
            Price = input.Price,
            Description = input.Description,
            CategoryId = input.CategoryId
        };

        foreach (var imageUrl in savedImages)
        {
            product.Images.Add(new ProductImage
            {
                ImageUrl = imageUrl
            });
        }

        _context.Products.Add(product);

        await _context.SaveChangesAsync(cancellationToken);

        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(
        int? id,
        CancellationToken cancellationToken)
    {
        if (id is null)
            return NotFound();

        var product = await _context.Products
            .AsNoTracking()
            .Include(item => item.Images)
            .FirstOrDefaultAsync(
                item => item.Id == id,
                cancellationToken);

        if (product is null)
            return NotFound();

        await LoadCategoriesAsync(
            product.CategoryId, cancellationToken);

        return View(new ProductFormViewModel
        {
            Id = product.Id,
            Name = product.Name,
            Price = product.Price,
            Description = product.Description,
            CategoryId = product.CategoryId,
            ImageUrl = product.ImageUrl,
            ExistingImages = product.Images.ToList()
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    [RequestSizeLimit(ProductImageService.MaximumRequestSize)]
    [RequestFormLimits(
        MultipartBodyLengthLimit =
            ProductImageService.MaximumRequestSize)]
    public async Task<IActionResult> Edit(
        int id,
        ProductFormViewModel input,
        CancellationToken cancellationToken)
    {
        if (id != input.Id)
            return NotFound();

        var product = await _context.Products
            .Include(item => item.Images)
            .FirstOrDefaultAsync(
                item => item.Id == id,
                cancellationToken);

        if (product is null)
            return NotFound();

        await ValidateCategoryAsync(
            input.CategoryId, cancellationToken);

        var newImages = input.Images
            .Where(image => image.Length > 0)
            .ToList();

        if (newImages.Count > ProductImageService.MaximumImagesPerProduct)
        {
            ModelState.AddModelError(
                nameof(input.Images),
                "You can upload a maximum of 10 images at once.");
        }

        if (!await _productImages.AreValidAsync(
            newImages, cancellationToken))
        {
            ModelState.AddModelError(
                nameof(input.Images),
                "One or more images are invalid.");
        }

        var removalIds = input.ImagesToRemove.Distinct().ToList();

        var existingImagesToRemove = product.Images
            .Where(image => removalIds.Contains(image.Id))
            .ToList();

        var remainingCount =
            product.Images.Count - existingImagesToRemove.Count;

        if (remainingCount + newImages.Count >
            ProductImageService.MaximumImagesPerProduct)
        {
            ModelState.AddModelError(
                nameof(input.Images),
                "A product can have a maximum of 10 images.");
        }

        var legacyImageWillRemain =
            !string.IsNullOrWhiteSpace(product.ImageUrl) &&
            !input.RemoveLegacyImage;

        if (remainingCount + newImages.Count == 0 &&
            !legacyImageWillRemain)
        {
            ModelState.AddModelError(
                nameof(input.Images),
                "A product must have at least one image.");
        }

        if (!ModelState.IsValid)
        {
            input.ExistingImages = product.Images.ToList();
            input.ImageUrl = product.ImageUrl;

            await LoadCategoriesAsync(
                input.CategoryId, cancellationToken);

            return View(input);
        }

        var savedImages = await _productImages.SaveManyAsync(
            newImages, cancellationToken);

        var previousLegacyImage = product.ImageUrl;

        product.Name = input.Name;
        product.Price = input.Price;
        product.Description = input.Description;
        product.CategoryId = input.CategoryId;

        foreach (var image in existingImagesToRemove)
        {
            product.Images.Remove(image);
            _context.ProductImages.Remove(image);
        }

        foreach (var imageUrl in savedImages)
        {
            product.Images.Add(new ProductImage
            {
                ImageUrl = imageUrl
            });
        }

        if (input.RemoveLegacyImage)
            product.ImageUrl = null;

        await _context.SaveChangesAsync(cancellationToken);

        foreach (var image in existingImagesToRemove)
            _productImages.Delete(image.ImageUrl);

        if (input.RemoveLegacyImage)
            _productImages.Delete(previousLegacyImage);

        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(
        int? id,
        CancellationToken cancellationToken)
    {
        if (id is null)
            return NotFound();

        var product = await _context.Products
            .AsNoTracking()
            .Include(item => item.Category)
            .Include(item => item.Images)
            .FirstOrDefaultAsync(
                item => item.Id == id,
                cancellationToken);

        return product is null ? NotFound() : View(product);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteConfirmed(
        int id,
        CancellationToken cancellationToken)
    {
        var product = await _context.Products
            .Include(item => item.Images)
            .FirstOrDefaultAsync(
                item => item.Id == id,
                cancellationToken);

        if (product is null)
            return NotFound();

        var isInOrders = await _context.OrderProducts.AnyAsync(
            orderProduct => orderProduct.ProductId == id,
            cancellationToken);

        if (isInOrders)
        {
            TempData["ErrorMessage"] =
                "This product is part of existing orders and can't be deleted.";

            return RedirectToAction(nameof(Index));
        }

        var imageUrls = product.Images
            .Select(image => image.ImageUrl)
            .Append(product.ImageUrl)
            .ToList();

        _context.Products.Remove(product);

        await _context.SaveChangesAsync(cancellationToken);

        foreach (var imageUrl in imageUrls)
            _productImages.Delete(imageUrl);

        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> CategoryProducts(
        int id,
        CancellationToken cancellationToken)
    {
        var category = await _context.Categories
            .AsNoTracking()
            .FirstOrDefaultAsync(
                item => item.Id == id,
                cancellationToken);

        if (category is null)
            return NotFound();

        ViewBag.CategoryName = category.Name;

        var products = await _context.Products
            .AsNoTracking()
            .Include(product => product.Images)
            .Where(product => product.CategoryId == id)
            .OrderBy(product => product.Name)
            .ToListAsync(cancellationToken);

        return View(products);
    }

    private async Task ValidateCategoryAsync(
        int? categoryId,
        CancellationToken cancellationToken)
    {
        if (categoryId is int id &&
            !await _context.Categories.AnyAsync(
                category => category.Id == id,
                cancellationToken))
        {
            ModelState.AddModelError(
                nameof(ProductFormViewModel.CategoryId),
                "Select an existing category.");
        }
    }

    private async Task LoadCategoriesAsync(
        int? selectedCategoryId,
        CancellationToken cancellationToken)
    {
        var categories = await _context.Categories
            .AsNoTracking()
            .OrderBy(category => category.Name)
            .ToListAsync(cancellationToken);

        ViewData["CategoryId"] = new SelectList(
            categories,
            "Id",
            "Name",
            selectedCategoryId);
    }
}
