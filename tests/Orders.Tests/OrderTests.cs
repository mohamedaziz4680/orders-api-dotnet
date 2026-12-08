using Orders.Domain;
using Xunit;

namespace Orders.Tests;

public class OrderTests
{
    [Fact]
    public void Total_sums_every_line()
    {
        var order = new Order(Guid.NewGuid(), "Buyer", new[]
        {
            new OrderItem("Keyboard", 25.50m, 2),
            new OrderItem("Hub", 40m, 1)
        }, DateTimeOffset.UtcNow);

        Assert.Equal(91.00m, order.Total);
        Assert.Equal(OrderStatus.Pending, order.Status);
    }

    [Fact]
    public void Order_without_items_is_rejected()
    {
        Assert.Throws<DomainException>(() =>
            new Order(Guid.NewGuid(), "Buyer", Array.Empty<OrderItem>(), DateTimeOffset.UtcNow));
    }

    [Fact]
    public void Item_with_zero_quantity_is_rejected()
    {
        Assert.Throws<DomainException>(() => new OrderItem("Keyboard", 10m, 0));
    }

    [Fact]
    public void Cancelling_twice_throws()
    {
        var order = new Order(Guid.NewGuid(), "Buyer",
            new[] { new OrderItem("Keyboard", 10m, 1) }, DateTimeOffset.UtcNow);

        order.Cancel();

        Assert.Throws<DomainException>(order.Cancel);
        Assert.Equal(OrderStatus.Cancelled, order.Status);
    }

    [Fact]
    public void Confirming_a_cancelled_order_throws()
    {
        var order = new Order(Guid.NewGuid(), "Buyer",
            new[] { new OrderItem("Keyboard", 10m, 1) }, DateTimeOffset.UtcNow);

        order.Cancel();

        Assert.Throws<DomainException>(order.Confirm);
    }
}
