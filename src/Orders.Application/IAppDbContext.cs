using Microsoft.EntityFrameworkCore;
using Orders.Domain;

namespace Orders.Application;

/// <summary>
/// The application layer talks to persistence only through this interface,
/// so handlers stay testable and the infrastructure stays swappable.
/// </summary>
public interface IAppDbContext
{
    DbSet<Order> Orders { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
