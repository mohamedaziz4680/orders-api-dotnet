using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Orders.Application;
using Orders.Domain;

namespace Orders.Infrastructure;

public sealed class AppDbContext : DbContext, IAppDbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Order> Orders => Set<Order>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var order = modelBuilder.Entity<Order>();
        order.ToTable("Orders");
        order.HasKey(o => o.Id);
        order.Property(o => o.CustomerName).IsRequired().HasMaxLength(120);
        order.Property(o => o.Status).HasConversion<string>().HasMaxLength(20);
        // SQLite cannot ORDER BY a DateTimeOffset, so it is stored as Unix milliseconds.
        var dateTimeOffset = new ValueConverter<DateTimeOffset, long>(
            value => value.ToUnixTimeMilliseconds(),
            value => DateTimeOffset.FromUnixTimeMilliseconds(value));
        order.Property(o => o.CreatedAt).HasConversion(dateTimeOffset).IsRequired();
        order.Ignore(o => o.Total);

        // Items is exposed as a read-only list; EF fills the private backing field.
        order.OwnsMany(o => o.Items, items =>
        {
            items.ToTable("OrderItems");
            items.WithOwner().HasForeignKey("OrderId");
            items.Property<int>("Id");
            items.HasKey("Id");
            items.Property(i => i.ProductName).IsRequired().HasMaxLength(200);
            items.Property(i => i.UnitPrice).HasColumnType("decimal(18,2)");
            items.Ignore(i => i.LineTotal);
        });
    }
}
