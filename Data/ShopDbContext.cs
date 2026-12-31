using Microsoft.EntityFrameworkCore;
using OnlineShop.Models;

namespace OnlineShop.Data
{
    // Entity Framework Core: every DbSet is a table in the database
    public class ShopDbContext : DbContext
    {
        public ShopDbContext(DbContextOptions<ShopDbContext> options) : base(options) { }

        public DbSet<User> Users => Set<User>();
        public DbSet<Category> Categories => Set<Category>();
        public DbSet<Product> Products => Set<Product>();
        public DbSet<Cart> Carts => Set<Cart>();
        public DbSet<CartItem> CartItems => Set<CartItem>();
        public DbSet<Checkout> Checkouts => Set<Checkout>();
        public DbSet<Order> Orders => Set<Order>();
        public DbSet<OrderItem> OrderItems => Set<OrderItem>();
        public DbSet<Review> Reviews => Set<Review>();

        // Order items that count for "most popular": items of orders that were not cancelled
        public IQueryable<OrderItem> CountedOrderItems =>
            OrderItems.Where(i => Orders.Any(o => o.Id == i.OrderId && o.Status != OrderStatus.Cancelled));

        // Products that customers (and the AI assistant) are allowed to see
        public IQueryable<Product> VisibleProducts =>
            Products.Where(p => !p.IsHidden && !p.IsRemoved);

        protected override void ConfigureConventions(ModelConfigurationBuilder builder)
        {
            // SQLite has no decimal type. Storing prices as numbers lets it sort and filter them.
            builder.Properties<decimal>().HaveConversion<double>();
        }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            builder.Entity<User>().HasIndex(u => u.Email).IsUnique();
            builder.Entity<Category>().HasIndex(c => c.Name).IsUnique();

            // The database itself refuses negative stock and invalid prices
            builder.Entity<Product>().ToTable(table =>
            {
                table.HasCheckConstraint("CK_Product_Stock", "StockQuantity >= 0");
                table.HasCheckConstraint("CK_Product_Price", "Price > 0");
            });

            builder.Entity<Product>()
                .HasOne(p => p.Category)
                .WithMany(c => c.Products)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Cart>().HasIndex(c => c.UserId).IsUnique();
            builder.Entity<Cart>().HasIndex(c => c.GuestKey).IsUnique();
            builder.Entity<CartItem>().HasIndex(i => new { i.CartId, i.ProductId }).IsUnique();

            // Prevents a second order for the same checkout (double click, refresh)
            builder.Entity<Order>().HasIndex(o => o.CheckoutId).IsUnique();

            builder.Entity<OrderItem>()
                .HasOne(i => i.Product)
                .WithMany()
                .OnDelete(DeleteBehavior.Restrict);

            // One review per customer per product (the database enforces it too)
            builder.Entity<Review>().HasIndex(r => new { r.ProductId, r.UserId }).IsUnique();
            builder.Entity<Review>().ToTable(table =>
            {
                table.HasCheckConstraint("CK_Review_Rating", "Rating BETWEEN 1 AND 5");
            });
        }
    }
}
