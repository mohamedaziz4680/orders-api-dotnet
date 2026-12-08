using Orders.Application.Orders;
using Xunit;

namespace Orders.Tests;

public class ValidationTests
{
    private readonly CreateOrderCommandValidator _validator = new();

    [Fact]
    public void Empty_items_fail_validation()
    {
        var result = _validator.Validate(new CreateOrderCommand("Buyer", Array.Empty<CreateOrderItem>()));
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateOrderCommand.Items));
    }

    [Fact]
    public void Negative_price_fails_validation()
    {
        var result = _validator.Validate(new CreateOrderCommand("Buyer", new[]
        {
            new CreateOrderItem("Keyboard", -1m, 1)
        }));
        Assert.False(result.IsValid);
    }

    [Fact]
    public void Missing_customer_name_fails_validation()
    {
        var result = _validator.Validate(new CreateOrderCommand("", new[]
        {
            new CreateOrderItem("Keyboard", 10m, 1)
        }));
        Assert.False(result.IsValid);
    }

    [Fact]
    public void A_well_formed_command_passes()
    {
        var result = _validator.Validate(new CreateOrderCommand("Buyer", new[]
        {
            new CreateOrderItem("Keyboard", 10m, 2)
        }));
        Assert.True(result.IsValid);
    }
}
