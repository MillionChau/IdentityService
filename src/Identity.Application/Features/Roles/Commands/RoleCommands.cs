using AutoMapper;
using FluentValidation;
using Identity.Application.Common.Exceptions;
using Identity.Application.DTOs;
using Identity.Domain.Contracts;
using Identity.Domain.Entities;
using MediatR;

namespace Identity.Application.Features.Roles.Commands;

public record CreateRoleCommand : IRequest<RoleDto>
{
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
}

public class CreateRoleCommandValidator : AbstractValidator<CreateRoleCommand>
{
    public CreateRoleCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Tên nhóm người dùng không được để trống.")
            .MaximumLength(100);
    }
}

public class CreateRoleCommandHandler : IRequestHandler<CreateRoleCommand, RoleDto>
{
    private readonly IRoleRepository _roleRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public CreateRoleCommandHandler(IRoleRepository roleRepository, IUnitOfWork unitOfWork, IMapper mapper)
    {
        _roleRepository = roleRepository;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<RoleDto> Handle(CreateRoleCommand request, CancellationToken cancellationToken)
    {
        var trimmedName = request.Name.Trim();
        if (await _roleRepository.ExistsByNameAsync(trimmedName, null, cancellationToken))
        {
            throw new BadRequestException($"Nhóm người dùng '{trimmedName}' đã tồn tại.");
        }

        var role = new Role
        {
            Id = Guid.NewGuid(),
            Name = trimmedName,
            Description = request.Description?.Trim(),
            IsDefault = false
        };

        await _roleRepository.AddAsync(role, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return _mapper.Map<RoleDto>(role);
    }
}

public record UpdateRoleCommand : IRequest<RoleDto>
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
}

public class UpdateRoleCommandHandler : IRequestHandler<UpdateRoleCommand, RoleDto>
{
    private static readonly HashSet<string> CoreRoles = new(StringComparer.OrdinalIgnoreCase)
    {
        "Admin", "Moderator", "GithubDeveloper", "Member", "Guest"
    };

    private readonly IRoleRepository _roleRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public UpdateRoleCommandHandler(IRoleRepository roleRepository, IUnitOfWork unitOfWork, IMapper mapper)
    {
        _roleRepository = roleRepository;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<RoleDto> Handle(UpdateRoleCommand request, CancellationToken cancellationToken)
    {
        var role = await _roleRepository.GetByIdWithCountsAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException("Role", request.Id);

        var trimmedName = request.Name.Trim();
        if (CoreRoles.Contains(role.Name) && !string.Equals(role.Name, trimmedName, StringComparison.Ordinal))
        {
            throw new BadRequestException($"Không được đổi tên nhóm mặc định '{role.Name}' của hệ thống.");
        }

        if (await _roleRepository.ExistsByNameAsync(trimmedName, role.Id, cancellationToken))
        {
            throw new BadRequestException($"Nhóm người dùng '{trimmedName}' đã tồn tại.");
        }

        role.Name = trimmedName;
        role.Description = request.Description?.Trim();

        await _roleRepository.UpdateAsync(role, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return _mapper.Map<RoleDto>(role);
    }
}

public record DeleteRoleCommand(Guid Id) : IRequest<bool>;

public class DeleteRoleCommandHandler : IRequestHandler<DeleteRoleCommand, bool>
{
    private static readonly HashSet<string> CoreRoles = new(StringComparer.OrdinalIgnoreCase)
    {
        "Admin", "Moderator", "GithubDeveloper", "Member", "Guest"
    };

    private readonly IRoleRepository _roleRepository;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteRoleCommandHandler(IRoleRepository roleRepository, IUnitOfWork unitOfWork)
    {
        _roleRepository = roleRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<bool> Handle(DeleteRoleCommand request, CancellationToken cancellationToken)
    {
        var role = await _roleRepository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException("Role", request.Id);

        if (CoreRoles.Contains(role.Name))
        {
            throw new BadRequestException($"Không thể xóa nhóm vai trò mặc định '{role.Name}' của hệ thống.");
        }

        var usersCount = await _roleRepository.CountUsersInRoleAsync(role.Id, cancellationToken);
        if (usersCount > 0)
        {
            throw new BadRequestException($"Không thể xóa nhóm '{role.Name}' vì đang có {usersCount} người dùng thuộc nhóm này.");
        }

        await _roleRepository.DeleteAsync(role, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return true;
    }
}
