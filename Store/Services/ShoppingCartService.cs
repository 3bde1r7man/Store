using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Store.Data;
using Store.Models;

namespace Store.Services;

public sealed class ShoppingCartService
{
    private const string SessionKey = "ShoppingCart";
    private const int MaximumQuantity = 99;
    private readonly ApplicationDbContext _context;

    public ShoppingCartService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<CartItem>> GetItemsAsync(ISession session, CancellationToken cancellationToken = default)
    {
        var quantities = ReadCart(session);
        if (quantities.Count == 0)
        {
            return Array.Empty<CartItem>();
        }

        var products = await _context.Products
            .AsNoTracking()
            .Where(product => quantities.Keys.Contains(product.Id))
            .OrderBy(product => product.Name)
            .ToListAsync(cancellationToken);

        var purchasableProducts = products.Where(product => product.Price is > 0).ToArray();
        var availableIds = purchasableProducts.Select(product => product.Id).ToHashSet();
        foreach (var unavailableId in quantities.Keys.Where(id => !availableIds.Contains(id)).ToArray())
        {
            quantities.Remove(unavailableId);
        }
        WriteCart(session, quantities);

        return purchasableProducts
            .Select(product => new CartItem
            {
                Id = product.Id,
                Name = product.Name ?? string.Empty,
                Price = product.Price!.Value,
                Quantity = quantities[product.Id]
            })
            .ToArray();
    }

    public async Task<bool> AddAsync(ISession session, int productId, CancellationToken cancellationToken = default)
    {
        var product = await _context.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(product => product.Id == productId, cancellationToken);
        if (product?.Price is null or <= 0)
        {
            return false;
        }

        var quantities = ReadCart(session);
        if (quantities.TryGetValue(productId, out var quantity))
        {
            if (quantity >= MaximumQuantity)
            {
                return false;
            }
            quantities[productId] = quantity + 1;
        }
        else
        {
            quantities.Add(productId, 1);
        }

        WriteCart(session, quantities);
        return true;
    }

    public bool SetQuantity(ISession session, int productId, int quantity)
    {
        var quantities = ReadCart(session);
        if (quantity is < 1 or > MaximumQuantity || !quantities.ContainsKey(productId))
        {
            return false;
        }

        quantities[productId] = quantity;
        WriteCart(session, quantities);
        return true;
    }

    public bool Remove(ISession session, int productId)
    {
        var quantities = ReadCart(session);
        var removed = quantities.Remove(productId);
        if (removed)
        {
            WriteCart(session, quantities);
        }
        return removed;
    }

    public void Clear(ISession session) => session.Remove(SessionKey);

    private static Dictionary<int, int> ReadCart(ISession session)
    {
        var serializedCart = session.GetString(SessionKey);
        if (string.IsNullOrEmpty(serializedCart))
        {
            return new Dictionary<int, int>();
        }

        var quantities = JsonSerializer.Deserialize<Dictionary<int, int>>(serializedCart)
            ?? throw new InvalidOperationException("The shopping cart session contains invalid data.");

        return quantities
            .Where(entry => entry.Key > 0 && entry.Value is >= 1 and <= MaximumQuantity)
            .ToDictionary(entry => entry.Key, entry => entry.Value);
    }

    private static void WriteCart(ISession session, Dictionary<int, int> quantities)
    {
        if (quantities.Count == 0)
        {
            session.Remove(SessionKey);
            return;
        }

        session.SetString(SessionKey, JsonSerializer.Serialize(quantities));
    }
}
