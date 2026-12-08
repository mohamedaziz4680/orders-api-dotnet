using FluentValidation;
using MediatR;
using Orders.Domain;

namespace Orders.Application.Orders;

public sealed record CreateOrderItem(string ProductName, decimal UnitPrice, int Quantity);

public sealed record CreateOrderCommand(string CustomerName, IReadOnlyList<CreateOrderItem> Items)
    : IRequest<Guid>;

public sealed class CreateOrderCommandValidator : AbstractValidator<CreateOrderCommand>
{
    public CreateOrderCommandValidator()
    {
        RuleFor(x => x.CustomerName)
            .NotEmpty().WithMessage("Customer name is required.")
            .MaximumLength(120);

        RuleFor(x => x.Items)
            .NotEmpty().WithMessage("At least one item is required.");

        RuleForEach(x => x.Items).ChildRules(item =>
        {
            item.RuleFor(i => i.ProductName).NotEmpty().MaximumLength(200);
            item.RuleFor(i => i.UnitPrice).GreaterThanOrEqualTo(0);
            item.RuleFor(i => i.Quantity).GreaterThan(0);
        });
    }
}

public sealed class CreateOrderCommandHandler : IRequestHandler<CreateOrderCommand, Guid>
{
    private readonly IAppDbContext _db;

    public CreateOrderCommandHandler(IAppDbContext db) => _db = db;

    public async Task<Guid> Handle(CreateOrderCommand request, CancellationToken cancellationToken)
    {
        var order = new Order(
            Guid.NewGuid(),
            request.CustomerName,
            request.Items.Select(i => new OrderItem(i.ProductName, i.UnitPrice, i.Quantity)),
            DateTimeOffset.UtcNow);

        _db.Orders.Add(order);
        await _db.SaveChangesAsync(cancellationToken);
        return order.Id;
    }
}
