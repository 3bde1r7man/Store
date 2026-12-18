# Store

An ASP.NET Core MVC storefront built with Razor views, ASP.NET Identity, Entity Framework Core, and SQLite.

## Features

- Browse the product catalog and category collections.
- Register and sign in with ASP.NET Identity.
- Add products to a per-session shopping cart; product names and prices are always loaded from the database.
- Place and review orders, with customer access restricted to their own order history and details.
- Administer products, categories, and order fulfillment status through role-protected MVC actions.
- Upload JPEG, PNG, or WebP product images (up to 25 MB) from the admin's computer; preview, replace, or remove images while editing. Files are stored under `Store\wwwroot\uploads\products`.
- Responsive storefront and management screens.

## Run locally

From the repository root:

```powershell
dotnet restore
dotnet run --project Store\Store.csproj
```

The SQLite connection is configured in `Store\appsettings.json`. Apply the existing EF Core migrations to a database with:

```powershell
dotnet ef database update --project Store\Store.csproj
```

The application requires a configured email sender for email-confirmed account registration. New accounts start with a zero balance; balance funding/payment processing is not implemented.

## Project structure

- `Store\Controllers`: MVC request handling and authorization.
- `Store\Data`: EF Core context and database configuration.
- `Store\Models`: persistent entities and cart display model.
- `Store\Services`: session-backed cart behavior and database-backed product lookup.
- `Store\ViewModels`: page-specific MVC view models.
- `Store\Views` and `Store\Areas\Identity`: storefront, admin, and identity views.