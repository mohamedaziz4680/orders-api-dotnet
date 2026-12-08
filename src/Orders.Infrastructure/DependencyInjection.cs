using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Orders.Application;
using Orders.Domain;

namespace Orders.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<AppDbContext>(options => options.UseSqlite(connectionString));
        services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>());
        return services;
    }

    /// <summary>Demo convenience: create the schema and insert two sample orders on first run.</summary>
    public static async Task SeedAsync(this IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.EnsureCreatedAsync();

        if (await db.Orders.AnyAsync()) return;

        db.Orders.Add(new Order(Guid.NewGuid(), "Demo Customer",
            new[] { new OrderItem("Wireless Keyboard", 25.50m, 2), new OrderItem("USB-C Hub", 40m, 1) },
            DateTimeOffset.UtcNow.AddMinutes(-30)));

        db.Orders.Add(new Order(Guid.NewGuid(), "Sample Buyer",
            new[] { new OrderItem("Laptop Stand", 18.75m, 1) },
            DateTimeOffset.UtcNow.AddMinutes(-10)));

        await db.SaveChangesAsync();
    }
}
