using Identity.Application.Common.Exceptions;
using Identity.Application.Common.Interfaces;
using Identity.Domain.Contracts;
using MediatR;

namespace Identity.Application.Features.Permissions.Commands;

public record GetRolePermissionsQuery(Guid RoleId) : IRequest<IReadOnlyList<Guid>>;

public class GetRolePermissionsQueryHandler : IRequestHandler<GetRolePermissionsQuery, IReadOnlyList<Guid>>
{
    private readonly IRoleRepository _roleRepository;
    private readonly IPermissionRepository _permissionRepository;

    public GetRolePermissionsQueryHandler(IRoleRepository roleRepository, IPermissionRepository permissionRepository)
    {
        _roleRepository = roleRepository;
        _permissionRepository = permissionRepository;
    }

    public async Task<IReadOnlyList<Guid>> Handle(GetRolePermissionsQuery request, CancellationToken cancellationToken)
    {
        _ = await _roleRepository.GetByIdAsync(request.RoleId, cancellationToken)
            ?? throw new NotFoundException("Role", request.RoleId);

        return await _permissionRepository.GetPermissionIdsByRoleIdAsync(request.RoleId, cancellationToken);
    }
}

public record UpdateRolePermissionsCommand : IRequest<bool>
{
    public Guid RoleId { get; init; }
    public List<Guid> PermissionIds { get; init; } = new();
}

public class UpdateRolePermissionsCommandHandler : IRequestHandler<UpdateRolePermissionsCommand, bool>
{
    private readonly IRoleRepository _roleRepository;
    private readonly IPermissionRepository _permissionRepository;
    private readonly IRedisCacheService _redisCacheService;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateRolePermissionsCommandHandler(
        IRoleRepository roleRepository,
        IPermissionRepository permissionRepository,
        IRedisCacheService redisCacheService,
        IUnitOfWork unitOfWork)
    {
        _roleRepository = roleRepository;
        _permissionRepository = permissionRepository;
        _redisCacheService = redisCacheService;
        _unitOfWork = unitOfWork;
    }

    public async Task<bool> Handle(UpdateRolePermissionsCommand request, CancellationToken cancellationToken)
    {
        _ = await _roleRepository.GetByIdAsync(request.RoleId, cancellationToken)
            ?? throw new NotFoundException("Role", request.RoleId);

        await _permissionRepository.ReplaceRolePermissionsAsync(request.RoleId, request.PermissionIds, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var userIds = await _roleRepository.GetUserIdsInRoleAsync(request.RoleId, cancellationToken);
        foreach (var uid in userIds)
        {
            await _redisCacheService.RemoveAsync($"user:profile:{uid}", cancellationToken);
        }

        return true;
    }
}
