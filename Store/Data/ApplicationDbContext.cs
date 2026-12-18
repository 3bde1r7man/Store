
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Store.Models;

namespace Store.Data;

public sealed class ApplicationDbContext : IdentityDbContext<User>
{
    public DbSet<Product> Products => Set<Product>();

    public DbSet<ProductImage> ProductImages => Set<ProductImage>();

    public DbSet<Category> Categories => Set<Category>();

    public DbSet<Order> Orders => Set<Order>();

    public DbSet<OrderProduct> OrderProducts => Set<OrderProduct>();

    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<IdentityRole>().HasData(
            new IdentityRole
            {
                Id = "b70bf57d-b8ae-43c1-8c3c-f740ad08e81f",
                Name = "Admin",
                NormalizedName = "ADMIN"
            },
            new IdentityRole
            {
                Id = "f0fd52b4-3646-43b0-a47e-cb1e0e026cd3",
                Name = "User",
                NormalizedName = "USER"
            });

        builder.ApplyConfiguration(new UserConfiguration());

        builder.Entity<OrderProduct>().ToTable("orderProducts");

        builder.Entity<Order>()
            .Property(order => order.PaymentMethod)
            .HasConversion<int>()
            .HasDefaultValue(PaymentMethod.CashOnDelivery);

        builder.Entity<Order>()
            .HasMany(order => order.OrderProducts)
            .WithOne(orderProduct => orderProduct.Order)
            .HasForeignKey(orderProduct => orderProduct.OrderId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<ProductImage>()
            .HasOne(image => image.Product)
            .WithMany(product => product.Images)
            .HasForeignKey(image => image.ProductId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class UserConfiguration :
    IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.Property(user => user.FirstName)
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(user => user.LastName)
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(user => user.Address)
            .HasMaxLength(255)
            .IsRequired();
    }
}
