using Identity.Domain.Contracts;
using Identity.Domain.Entities;
using Identity.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Identity.Infrastructure.Repositories;

public class PermissionRepository : BaseRepository<Permission>, IPermissionRepository
{
    public PermissionRepository(IdentityDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<Permission>> GetPermissionsByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var rolePermissions = await _context.UserRoles
            .Where(ur => ur.UserId == userId)
            .SelectMany(ur => ur.Role.RolePermissions.Select(rp => rp.Permission))
            .Distinct()
            .ToListAsync(cancellationToken);

        return rolePermissions;
    }

    public async Task<IReadOnlyList<Permission>> GetByMenuIdAsync(Guid menuId, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Where(p => p.MenuId == menuId)
            .OrderBy(p => p.Code)
            .ToListAsync(cancellationToken);
    }

    public async Task<Permission?> GetByCodeAsync(string code, CancellationToken cancellationToken = default)
    {
        var normalized = code.Trim().ToLower();
        return await _dbSet.FirstOrDefaultAsync(p => p.Code.ToLower() == normalized, cancellationToken);
    }

    public async Task<IReadOnlyList<Guid>> GetPermissionIdsByRoleIdAsync(Guid roleId, CancellationToken cancellationToken = default)
    {
        return await _context.RolePermissions
            .Where(rp => rp.RoleId == roleId)
            .Select(rp => rp.PermissionId)
            .ToListAsync(cancellationToken);
    }

    public async Task ReplaceRolePermissionsAsync(Guid roleId, IEnumerable<Guid> permissionIds, CancellationToken cancellationToken = default)
    {
        var existing = await _context.RolePermissions
            .Where(rp => rp.RoleId == roleId)
            .ToListAsync(cancellationToken);

        if (existing.Count > 0)
        {
            _context.RolePermissions.RemoveRange(existing);
        }

        var distinctIds = permissionIds.Distinct().ToList();
        if (distinctIds.Count > 0)
        {
            var newLinks = distinctIds.Select(pid => new RolePermission
            {
                RoleId = roleId,
                PermissionId = pid,
                CreatedAt = DateTime.UtcNow
            });
            await _context.RolePermissions.AddRangeAsync(newLinks, cancellationToken);
        }
    }
}
