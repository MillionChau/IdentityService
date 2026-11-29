using Identity.Domain.Contracts;
using Identity.Domain.Entities;
using Identity.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Identity.Infrastructure.Repositories;

public class MenuRepository : BaseRepository<Menu>, IMenuRepository
{
    public MenuRepository(IdentityDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<Menu>> GetMenusForUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var permissions = (await _context.UserRoles
            .Where(ur => ur.UserId == userId)
            .SelectMany(ur => ur.Role.RolePermissions.Select(rp => rp.Permission.Code))
            .Distinct()
            .ToListAsync(cancellationToken)).ToHashSet(StringComparer.OrdinalIgnoreCase);

        var allMenus = await _dbSet
            .Include(m => m.Children)
                .ThenInclude(c => c.Actions)
            .Include(m => m.Actions)
            .Where(m => m.IsActive)
            .OrderBy(m => m.Order)
            .ToListAsync(cancellationToken);

        // Filter root & child menus matching user permissions or having no required permission
        var rootMenus = allMenus
            .Where(m => m.ParentId == null && (string.IsNullOrEmpty(m.RequiredPermission) || permissions.Contains(m.RequiredPermission)))
            .ToList();

        foreach (var root in rootMenus)
        {
            root.Children = root.Children
                .Where(c => c.IsActive && (string.IsNullOrEmpty(c.RequiredPermission) || permissions.Contains(c.RequiredPermission)))
                .OrderBy(c => c.Order)
                .ToList();
        }

        return rootMenus;
    }

    public async Task<IReadOnlyList<Menu>> GetMenuTreeWithActionsAsync(CancellationToken cancellationToken = default)
    {
        var allMenus = await _dbSet
            .Include(m => m.Children)
                .ThenInclude(c => c.Actions)
            .Include(m => m.Actions)
            .OrderBy(m => m.Order)
            .ToListAsync(cancellationToken);

        return allMenus.Where(m => m.ParentId == null).ToList();
    }

    public async Task<Menu?> GetByCodeAsync(string code, CancellationToken cancellationToken = default)
    {
        var normalized = code.Trim().ToLower();
        return await _dbSet.FirstOrDefaultAsync(m => m.Code.ToLower() == normalized, cancellationToken);
    }

    public async Task<Menu?> GetByIdWithActionsAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Include(m => m.Children)
            .Include(m => m.Actions)
            .FirstOrDefaultAsync(m => m.Id == id, cancellationToken);
    }
}
