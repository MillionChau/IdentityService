using AutoMapper;
using FluentValidation;
using Identity.Application.Common.Exceptions;
using Identity.Application.Common.Interfaces;
using Identity.Application.DTOs;
using Identity.Domain.Contracts;
using Identity.Domain.Enums;
using MediatR;

namespace Identity.Application.Features.Users.Commands.AssignUserRole;

public record AssignUserRoleCommand : IRequest<UserDto>
{
    public Guid UserId { get; init; }
    public string RoleName { get; init; } = string.Empty;
}

public class AssignUserRoleCommandValidator : AbstractValidator<AssignUserRoleCommand>
{
    public AssignUserRoleCommandValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.RoleName).NotEmpty().WithMessage("Tên vai trò không được để trống.");
    }
}

public class AssignUserRoleCommandHandler : IRequestHandler<AssignUserRoleCommand, UserDto>
{
    private static readonly Guid RootAdminUserId = Guid.Parse("00000000-0000-0000-0000-000000000001");

    private readonly IUserRepository _userRepository;
    private readonly IRoleRepository _roleRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IRedisCacheService _redisCacheService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public AssignUserRoleCommandHandler(
        IUserRepository userRepository,
        IRoleRepository roleRepository,
        ICurrentUserService currentUserService,
        IRedisCacheService redisCacheService,
        IUnitOfWork unitOfWork,
        IMapper mapper)
    {
        _userRepository = userRepository;
        _roleRepository = roleRepository;
        _currentUserService = currentUserService;
        _redisCacheService = redisCacheService;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<UserDto> Handle(AssignUserRoleCommand request, CancellationToken cancellationToken)
    {
        if (request.UserId == RootAdminUserId)
        {
            throw new BadRequestException("Không thể thay đổi vai trò của tài khoản Quản trị viên tối cao (Root Admin).");
        }

        if (_currentUserService.UserId.HasValue && _currentUserService.UserId.Value == request.UserId)
        {
            throw new BadRequestException("Không thể tự thay đổi vai trò của chính mình.");
        }

        var user = await _userRepository.GetUserWithRolesAndPermissionsAsync(request.UserId, cancellationToken)
            ?? throw new NotFoundException("User", request.UserId);

        var targetRole = await _roleRepository.GetByNameAsync(request.RoleName, cancellationToken)
            ?? throw new BadRequestException($"Vai trò '{request.RoleName}' không tồn tại trong hệ thống.");

        if (string.Equals(targetRole.Name, "Guest", StringComparison.OrdinalIgnoreCase))
        {
            throw new BadRequestException("Vai trò Guest chỉ dành cho khách vãng lai chưa đăng nhập.");
        }

        if (string.Equals(targetRole.Name, "GithubDeveloper", StringComparison.OrdinalIgnoreCase))
        {
            var hasGithubLogin = user.PrimaryProvider == AuthProvider.Github
                || user.ExternalLogins.Any(el => el.Provider == AuthProvider.Github);

            if (!hasGithubLogin)
            {
                throw new BadRequestException("Vai trò GithubDeveloper yêu cầu tài khoản đã đăng nhập hoặc liên kết qua GitHub.");
            }
        }

        await _roleRepository.ReplaceUserRoleAsync(user.Id, targetRole.Id, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _redisCacheService.RemoveAsync($"user:profile:{user.Id}", cancellationToken);

        var updatedUser = await _userRepository.GetUserWithRolesAndPermissionsAsync(user.Id, cancellationToken) ?? user;
        return _mapper.Map<UserDto>(updatedUser);
    }
}
