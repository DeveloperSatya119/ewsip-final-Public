using ewsip.domain.Entities;
using ewsip.infrastructure.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ewsip.infrastructure.Persistence;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductImage> ProductImages => Set<ProductImage>();
    public DbSet<PaymentType> PaymentTypes => Set<PaymentType>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<CustomerProductMessage> CustomerProductMessages => Set<CustomerProductMessage>();
    public DbSet<CustomerAddress> CustomerAddresses => Set<CustomerAddress>();
    public DbSet<ProductReview> ProductReviews => Set<ProductReview>();
    public DbSet<ApplicationLog> ApplicationLogs => Set<ApplicationLog>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Category>(entity => { entity.Property(x => x.Name).HasMaxLength(100).IsRequired(); });
        builder.Entity<Product>(entity =>
        {
            entity.Property(x => x.Name).HasMaxLength(150).IsRequired();
            entity.Property(x => x.Slug).HasMaxLength(200).IsRequired();
            entity.Property(x => x.HsnCode).HasMaxLength(30).IsRequired();
            entity.Property(x => x.Price).HasPrecision(18, 2);
            entity.Property(x => x.OldPrice).HasPrecision(18, 2);
            entity.HasOne(x => x.Category).WithMany(x => x.Products).HasForeignKey(x => x.CategoryId);
        });
        builder.Entity<ProductImage>(entity =>
        {
            entity.Property(x => x.ImageUrl).HasMaxLength(500).IsRequired();
            entity.HasIndex(x => new { x.ProductId, x.SortOrder });
            entity.HasOne(x => x.Product).WithMany(x => x.Images).HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Cascade);
        });
        builder.Entity<PaymentType>(entity =>
        {
            entity.Property(x => x.Name).HasMaxLength(80).IsRequired();
            entity.Property(x => x.Code).HasMaxLength(50).IsRequired();
        });
        builder.Entity<Order>(entity =>
        {
            entity.Property(x => x.OrderNumber).HasMaxLength(40).IsRequired();
            entity.Property(x => x.TotalAmount).HasPrecision(18, 2);
            entity.HasOne(x => x.PaymentType).WithMany().HasForeignKey(x => x.PaymentTypeId);
        });
        builder.Entity<OrderItem>(entity =>
        {
            entity.Property(x => x.UnitPrice).HasPrecision(18, 2);
            entity.Property(x => x.TotalPrice).HasPrecision(18, 2);
            entity.HasOne(x => x.Order).WithMany(x => x.Items).HasForeignKey(x => x.OrderId);
        });
        builder.Entity<CustomerProductMessage>(entity =>
        {
            entity.Property(x => x.ApplicationUserId).HasMaxLength(255).IsRequired();
            entity.Property(x => x.CustomerName).HasMaxLength(150).IsRequired();
            entity.Property(x => x.PhoneNumber).HasMaxLength(40).IsRequired();
            entity.Property(x => x.RequestType).HasMaxLength(40).IsRequired();
            entity.Property(x => x.Status).HasMaxLength(40).IsRequired();
            entity.HasOne(x => x.Order).WithMany().HasForeignKey(x => x.OrderId);
            entity.HasOne(x => x.OrderItem).WithMany().HasForeignKey(x => x.OrderItemId);
            entity.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId);
        });
        builder.Entity<CustomerAddress>(entity =>
        {
            entity.Property(x => x.ApplicationUserId).HasMaxLength(255).IsRequired();
            entity.Property(x => x.Label).HasMaxLength(80).IsRequired();
            entity.Property(x => x.PostalCode).HasMaxLength(20).IsRequired();
            entity.HasIndex(x => x.ApplicationUserId);
        });
        builder.Entity<ProductReview>(entity =>
        {
            entity.Property(x => x.ApplicationUserId).HasMaxLength(255).IsRequired();
            entity.Property(x => x.CustomerName).HasMaxLength(150).IsRequired();
            entity.Property(x => x.ReviewText).HasMaxLength(1000).IsRequired();
            entity.HasIndex(x => new { x.OrderItemId, x.ApplicationUserId }).IsUnique();
            entity.HasIndex(x => new { x.ProductId, x.Status });
            entity.HasOne(x => x.Product).WithMany(x => x.Reviews).HasForeignKey(x => x.ProductId);
            entity.HasOne(x => x.Order).WithMany().HasForeignKey(x => x.OrderId);
            entity.HasOne(x => x.OrderItem).WithMany().HasForeignKey(x => x.OrderItemId);
        });
        builder.Entity<ApplicationLog>(entity =>
        {
            entity.Property(x => x.Level).HasMaxLength(20).IsRequired();
            entity.Property(x => x.Source).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Message).HasMaxLength(1000).IsRequired();
            entity.Property(x => x.ExceptionType).HasMaxLength(300).IsRequired();
            entity.Property(x => x.RequestPath).HasMaxLength(500).IsRequired();
            entity.Property(x => x.RequestMethod).HasMaxLength(20).IsRequired();
            entity.Property(x => x.UserName).HasMaxLength(255).IsRequired();
            entity.Property(x => x.CorrelationId).HasMaxLength(80).IsRequired();
            entity.HasIndex(x => x.CreatedOnUtc);
            entity.HasIndex(x => x.Level);
        });
    }
}
