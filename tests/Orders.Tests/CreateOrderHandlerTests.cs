using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Orders.Application.Orders;
using Orders.Infrastructure;
using Xunit;

namespace Orders.Tests;

public class CreateOrderHandlerTests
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
    public async Task Handler_persists_the_order_and_returns_its_id()
    {
        var (db, connection) = CreateDb();
        using (connection)
        {
            var handler = new CreateOrderCommandHandler(db);

            var id = await handler.Handle(new CreateOrderCommand("Demo Customer", new[]
            {
                new CreateOrderItem("Wireless Keyboard", 25.50m, 2),
                new CreateOrderItem("USB-C Hub", 40m, 1)
            }), CancellationToken.None);

            var saved = await db.Orders.Include(o => o.Items).SingleAsync(o => o.Id == id);

            Assert.Equal("Demo Customer", saved.CustomerName);
            Assert.Equal(2, saved.Items.Count);
            Assert.Equal(91.00m, saved.Total);
        }
    }

    [Fact]
    public async Task Query_returns_the_projection_with_the_total()
    {
        var (db, connection) = CreateDb();
        using (connection)
        {
            var id = await new CreateOrderCommandHandler(db).Handle(
                new CreateOrderCommand("Demo Customer", new[] { new CreateOrderItem("Stand", 18.75m, 3) }),
                CancellationToken.None);

            var dto = await new GetOrderQueryHandler(db).Handle(new GetOrderQuery(id), CancellationToken.None);

            Assert.NotNull(dto);
            Assert.Equal(56.25m, dto!.Total);
            Assert.Equal("Pending", dto.Status);
            Assert.Single(dto.Items);
        }
    }

    [Fact]
    public async Task Query_for_an_unknown_id_returns_null()
    {
        var (db, connection) = CreateDb();
        using (connection)
        {
            var dto = await new GetOrderQueryHandler(db).Handle(new GetOrderQuery(Guid.NewGuid()), CancellationToken.None);
            Assert.Null(dto);
        }
    }
}
