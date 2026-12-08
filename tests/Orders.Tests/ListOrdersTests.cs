using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Orders.Application.Orders;
using Orders.Infrastructure;
using Xunit;

namespace Orders.Tests;

public class ListOrdersTests
{
    private static (AppDbContext Db, SqliteConnection Connection) CreateDb()
    {
        var connection = new SqliteConnection("Filename=:memory:");
        connection.Open();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options;
        var db = new AppDbContext(options);
        db.Database.EnsureCreated();
        return (db, connection);
    }

    [Fact]
    public async Task Listing_returns_the_newest_orders_first_and_pages_them()
    {
        var (db, connection) = CreateDb();
        using (connection)
        {
            var handler = new CreateOrderCommandHandler(db);
            for (var i = 1; i <= 3; i++)
            {
                await handler.Handle(new CreateOrderCommand($"Buyer {i}", new[]
                {
                    new CreateOrderItem($"Item {i}", 10m * i, 1)
                }), CancellationToken.None);
                await Task.Delay(2); // keep CreatedAt ordering unambiguous
            }

            var firstPage = await new ListOrdersQueryHandler(db).Handle(new ListOrdersQuery(1, 2), CancellationToken.None);
            var secondPage = await new ListOrdersQueryHandler(db).Handle(new ListOrdersQuery(2, 2), CancellationToken.None);

            Assert.Equal(2, firstPage.Count);
            Assert.Single(secondPage);
            Assert.Equal("Buyer 3", firstPage[0].CustomerName);
            Assert.Equal("Buyer 2", firstPage[1].CustomerName);
            Assert.Equal("Buyer 1", secondPage[0].CustomerName);
        }
    }
}
