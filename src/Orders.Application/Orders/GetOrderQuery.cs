using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Orders.Application.Orders;

public sealed record OrderItemDto(string ProductName, decimal UnitPrice, int Quantity, decimal LineTotal);

public sealed record OrderDto(
    Guid Id,
    string CustomerName,
    string Status,
    DateTimeOffset CreatedAt,
    decimal Total,
    IReadOnlyList<OrderItemDto> Items);

public sealed record GetOrderQuery(Guid Id) : IRequest<OrderDto?>;

public sealed class GetOrderQueryHandler : IRequestHandler<GetOrderQuery, OrderDto?>
{
    private readonly IAppDbContext _db;

    public GetOrderQueryHandler(IAppDbContext db) => _db = db;

    public async Task<OrderDto?> Handle(GetOrderQuery request, CancellationToken cancellationToken)
    {
        var order = await _db.Orders
            .AsNoTracking()
            .FirstOrDefaultAsync(o => o.Id == request.Id, cancellationToken);

        if (order is null) return null;

        return new OrderDto(
            order.Id,
            order.CustomerName,
            order.Status.ToString(),
            order.CreatedAt,
            order.Total,
            order.Items
                .Select(i => new OrderItemDto(i.ProductName, i.UnitPrice, i.Quantity, i.LineTotal))
                .ToList());
    }
}

public sealed record ListOrdersQuery(int Page, int PageSize) : IRequest<IReadOnlyList<OrderDto>>;

public sealed class ListOrdersQueryHandler : IRequestHandler<ListOrdersQuery, IReadOnlyList<OrderDto>>
{
    private readonly IAppDbContext _db;

    public ListOrdersQueryHandler(IAppDbContext db) => _db = db;

    public async Task<IReadOnlyList<OrderDto>> Handle(ListOrdersQuery request, CancellationToken cancellationToken)
    {
        var page = request.Page < 1 ? 1 : request.Page;
        var size = request.PageSize is < 1 or > 100 ? 20 : request.PageSize;

        return await _db.Orders
            .AsNoTracking()
            .OrderByDescending(o => o.CreatedAt)
            .Skip((page - 1) * size)
            .Take(size)
            .Select(o => new OrderDto(
                o.Id,
                o.CustomerName,
                o.Status.ToString(),
                o.CreatedAt,
                o.Total,
                o.Items.Select(i => new OrderItemDto(i.ProductName, i.UnitPrice, i.Quantity, i.LineTotal)).ToList()))
            .ToListAsync(cancellationToken);
    }
}
