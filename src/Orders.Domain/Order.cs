namespace Orders.Domain;

public enum OrderStatus
{
    Pending = 0,
    Confirmed = 1,
    Cancelled = 2
}

/// <summary>
/// Order aggregate root. All state changes go through methods so the
/// invariants (at least one item, positive quantity, no negative price)
/// cannot be bypassed from the outside.
/// </summary>
public sealed class Order
{
    private readonly List<OrderItem> _items = new();

    public Guid Id { get; private set; }
    public string CustomerName { get; private set; } = string.Empty;
    public OrderStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public IReadOnlyList<OrderItem> Items => _items;
    public decimal Total => _items.Sum(i => i.LineTotal);

    private Order() { } // EF Core

    public Order(Guid id, string customerName, IEnumerable<OrderItem> items, DateTimeOffset createdAt)
    {
        if (string.IsNullOrWhiteSpace(customerName))
            throw new DomainException("Customer name is required.");

        var itemList = items?.ToList() ?? new List<OrderItem>();
        if (itemList.Count == 0)
            throw new DomainException("An order must contain at least one item.");

        Id = id == Guid.Empty ? Guid.NewGuid() : id;
        CustomerName = customerName.Trim();
        _items.AddRange(itemList);
        Status = OrderStatus.Pending;
        CreatedAt = createdAt;
    }

    public void Confirm()
    {
        if (Status != OrderStatus.Pending)
            throw new DomainException($"Only a pending order can be confirmed (current: {Status}).");

        Status = OrderStatus.Confirmed;
    }

    public void Cancel()
    {
        if (Status == OrderStatus.Cancelled)
            throw new DomainException("Order is already cancelled.");

        Status = OrderStatus.Cancelled;
    }
}

public sealed class OrderItem
{
    public string ProductName { get; private set; } = string.Empty;
    public decimal UnitPrice { get; private set; }
    public int Quantity { get; private set; }
    public decimal LineTotal => UnitPrice * Quantity;

    private OrderItem() { } // EF Core

    public OrderItem(string productName, decimal unitPrice, int quantity)
    {
        if (string.IsNullOrWhiteSpace(productName))
            throw new DomainException("Product name is required.");
        if (unitPrice < 0)
            throw new DomainException("Unit price cannot be negative.");
        if (quantity <= 0)
            throw new DomainException("Quantity must be greater than zero.");

        ProductName = productName.Trim();
        UnitPrice = unitPrice;
        Quantity = quantity;
    }
}

public sealed class DomainException : Exception
{
    public DomainException(string message) : base(message) { }
}
