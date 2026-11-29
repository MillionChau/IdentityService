using Identity.Domain.Contracts;
using Identity.Domain.Entities;

namespace Identity.Domain.Contracts;

public interface IMenuRepository : IRepository<Menu>
{
    Task<IReadOnlyList<Menu>> GetMenusForUserAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Menu>> GetMenuTreeWithActionsAsync(CancellationToken cancellationToken = default);
    Task<Menu?> GetByCodeAsync(string code, CancellationToken cancellationToken = default);
    Task<Menu?> GetByIdWithActionsAsync(Guid id, CancellationToken cancellationToken = default);
}
