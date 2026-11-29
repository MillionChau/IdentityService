using AutoMapper;
using Identity.Application.Common.Exceptions;
using Identity.Application.DTOs;
using Identity.Domain.Contracts;
using Identity.Domain.Entities;
using Identity.Domain.Enums;
using MediatR;

namespace Identity.Application.Features.Menus.Commands;

public record CreateMenuCommand : IRequest<MenuDto>
{
    public string Code { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string? Path { get; init; }
    public string? Icon { get; init; }
    public Guid? ParentId { get; init; }
    public int Order { get; init; }
    public string? RequiredPermission { get; init; }
    public bool IsActive { get; init; } = true;
}

public class CreateMenuCommandHandler : IRequestHandler<CreateMenuCommand, MenuDto>
{
    private readonly IMenuRepository _menuRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public CreateMenuCommandHandler(IMenuRepository menuRepository, IUnitOfWork unitOfWork, IMapper mapper)
    {
        _menuRepository = menuRepository;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<MenuDto> Handle(CreateMenuCommand request, CancellationToken cancellationToken)
    {
        var code = request.Code.Trim().ToUpperInvariant();
        if (await _menuRepository.GetByCodeAsync(code, cancellationToken) != null)
        {
            throw new BadRequestException($"Mã chức năng '{code}' đã tồn tại.");
        }

        var menu = new Menu
        {
            Id = Guid.NewGuid(),
            Code = code,
            Name = request.Name.Trim(),
            Path = request.Path?.Trim(),
            Icon = request.Icon?.Trim(),
            ParentId = request.ParentId,
            Order = request.Order,
            RequiredPermission = request.RequiredPermission?.Trim(),
            IsActive = request.IsActive
        };

        await _menuRepository.AddAsync(menu, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return _mapper.Map<MenuDto>(menu);
    }
}

public record UpdateMenuCommand : IRequest<MenuDto>
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? Path { get; init; }
    public string? Icon { get; init; }
    public Guid? ParentId { get; init; }
    public int Order { get; init; }
    public string? RequiredPermission { get; init; }
    public bool IsActive { get; init; } = true;
}

public class UpdateMenuCommandHandler : IRequestHandler<UpdateMenuCommand, MenuDto>
{
    private readonly IMenuRepository _menuRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public UpdateMenuCommandHandler(IMenuRepository menuRepository, IUnitOfWork unitOfWork, IMapper mapper)
    {
        _menuRepository = menuRepository;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<MenuDto> Handle(UpdateMenuCommand request, CancellationToken cancellationToken)
    {
        var menu = await _menuRepository.GetByIdWithActionsAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException("Menu", request.Id);

        menu.Name = request.Name.Trim();
        menu.Path = request.Path?.Trim();
        menu.Icon = request.Icon?.Trim();
        menu.ParentId = request.ParentId;
        menu.Order = request.Order;
        menu.RequiredPermission = request.RequiredPermission?.Trim();
        menu.IsActive = request.IsActive;

        await _menuRepository.UpdateAsync(menu, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return _mapper.Map<MenuDto>(menu);
    }
}

public record DeleteMenuCommand(Guid Id) : IRequest<bool>;

public class DeleteMenuCommandHandler : IRequestHandler<DeleteMenuCommand, bool>
{
    private readonly IMenuRepository _menuRepository;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteMenuCommandHandler(IMenuRepository menuRepository, IUnitOfWork unitOfWork)
    {
        _menuRepository = menuRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<bool> Handle(DeleteMenuCommand request, CancellationToken cancellationToken)
    {
        var menu = await _menuRepository.GetByIdWithActionsAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException("Menu", request.Id);

        if (menu.Children.Count > 0)
        {
            throw new BadRequestException("Không thể xóa chức năng đang chứa chức năng con.");
        }

        if (menu.Actions.Count > 0)
        {
            throw new BadRequestException("Không thể xóa chức năng đang có thao tác con. Vui lòng xóa các thao tác trước.");
        }

        await _menuRepository.DeleteAsync(menu, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return true;
    }
}

public record CreateMenuActionCommand : IRequest<PermissionDto>
{
    public Guid MenuId { get; init; }
    public string Code { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
}

public class CreateMenuActionCommandHandler : IRequestHandler<CreateMenuActionCommand, PermissionDto>
{
    private readonly IMenuRepository _menuRepository;
    private readonly IPermissionRepository _permissionRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public CreateMenuActionCommandHandler(
        IMenuRepository menuRepository,
        IPermissionRepository permissionRepository,
        IUnitOfWork unitOfWork,
        IMapper mapper)
    {
        _menuRepository = menuRepository;
        _permissionRepository = permissionRepository;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<PermissionDto> Handle(CreateMenuActionCommand request, CancellationToken cancellationToken)
    {
        var menu = await _menuRepository.GetByIdAsync(request.MenuId, cancellationToken)
            ?? throw new NotFoundException("Menu", request.MenuId);

        var code = request.Code.Trim().ToUpperInvariant();
        if (await _permissionRepository.GetByCodeAsync(code, cancellationToken) != null)
        {
            throw new BadRequestException($"Mã thao tác '{code}' đã tồn tại.");
        }

        var permission = new Permission
        {
            Id = Guid.NewGuid(),
            Code = code,
            Name = request.Name.Trim(),
            Description = request.Description?.Trim(),
            Module = menu.Code,
            MenuId = menu.Id,
            Type = PermissionType.Role
        };

        await _permissionRepository.AddAsync(permission, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return _mapper.Map<PermissionDto>(permission);
    }
}

public record UpdateMenuActionCommand : IRequest<PermissionDto>
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
}

public class UpdateMenuActionCommandHandler : IRequestHandler<UpdateMenuActionCommand, PermissionDto>
{
    private readonly IPermissionRepository _permissionRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public UpdateMenuActionCommandHandler(IPermissionRepository permissionRepository, IUnitOfWork unitOfWork, IMapper mapper)
    {
        _permissionRepository = permissionRepository;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<PermissionDto> Handle(UpdateMenuActionCommand request, CancellationToken cancellationToken)
    {
        var permission = await _permissionRepository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException("Permission", request.Id);

        permission.Name = request.Name.Trim();
        permission.Description = request.Description?.Trim();

        await _permissionRepository.UpdateAsync(permission, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return _mapper.Map<PermissionDto>(permission);
    }
}

public record DeleteMenuActionCommand(Guid Id) : IRequest<bool>;

public class DeleteMenuActionCommandHandler : IRequestHandler<DeleteMenuActionCommand, bool>
{
    private readonly IPermissionRepository _permissionRepository;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteMenuActionCommandHandler(IPermissionRepository permissionRepository, IUnitOfWork unitOfWork)
    {
        _permissionRepository = permissionRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<bool> Handle(DeleteMenuActionCommand request, CancellationToken cancellationToken)
    {
        var permission = await _permissionRepository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException("Permission", request.Id);

        await _permissionRepository.DeleteAsync(permission, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return true;
    }
}
