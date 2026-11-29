using FluentValidation;
using Identity.Application.Common.Exceptions;
using Identity.Application.Common.Interfaces;
using Identity.Application.DTOs;
using Identity.Domain.Contracts;
using Identity.Domain.Enums;
using MediatR;

namespace Identity.Application.Features.Auth.Commands.RefreshToken;

public record RefreshTokenCommand : IRequest<TokenDto>
{
    public string AccessToken { get; init; } = string.Empty;
    public string RefreshToken { get; init; } = string.Empty;
}

public class RefreshTokenCommandValidator : AbstractValidator<RefreshTokenCommand>
{
    public RefreshTokenCommandValidator()
    {
        RuleFor(v => v.AccessToken).NotEmpty().WithMessage("AccessToken is required.");
        RuleFor(v => v.RefreshToken).NotEmpty().WithMessage("RefreshToken is required.");
    }
}

public class RefreshTokenCommandHandler : IRequestHandler<RefreshTokenCommand, TokenDto>
{
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly IUserRepository _userRepository;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly IPermissionRepository _permissionRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IRedisCacheService _redisCacheService;

    public RefreshTokenCommandHandler(
        IRefreshTokenRepository refreshTokenRepository,
        IUserRepository userRepository,
        IJwtTokenService jwtTokenService,
        IPermissionRepository permissionRepository,
        IUnitOfWork unitOfWork,
        IRedisCacheService redisCacheService)
    {
        _refreshTokenRepository = refreshTokenRepository;
        _userRepository = userRepository;
        _jwtTokenService = jwtTokenService;
        _permissionRepository = permissionRepository;
        _unitOfWork = unitOfWork;
        _redisCacheService = redisCacheService;
    }

    public async Task<TokenDto> Handle(RefreshTokenCommand request, CancellationToken cancellationToken)
    {
        if (await _redisCacheService.IsTokenBlacklistedAsync(request.RefreshToken, cancellationToken) ||
            await _redisCacheService.IsTokenBlacklistedAsync(request.AccessToken, cancellationToken))
        {
            throw new BadRequestException("Token đã bị thu hồi.");
        }

        var principal = _jwtTokenService.GetPrincipalFromExpiredToken(request.AccessToken);
        if (principal == null)
        {
            throw new BadRequestException("Access token không hợp lệ.");
        }

        var storedToken = await _refreshTokenRepository.GetByTokenAsync(request.RefreshToken, cancellationToken);
        if (storedToken == null)
        {
            throw new BadRequestException("Refresh token không tồn tại.");
        }

        var principalUserId = principal.FindFirst("user_id")?.Value
            ?? principal.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
            ?? principal.FindFirst("sub")?.Value;
        if (!Guid.TryParse(principalUserId, out var parsedUserId) || parsedUserId != storedToken.UserId)
        {
            throw new BadRequestException("Access token và Refresh token không khớp.");
        }

        if (storedToken.ExpiryDate < DateTime.UtcNow)
        {
            throw new BadRequestException("Refresh token đã hết hạn.");
        }

        if (storedToken.IsRevoked)
        {
            throw new BadRequestException("Refresh token đã bị thu hồi.");
        }

        if (storedToken.IsUsed)
        {
            throw new BadRequestException("Refresh token đã qua sử dụng.");
        }

        var user = await _userRepository.GetUserWithRolesAndPermissionsAsync(storedToken.UserId, cancellationToken)
            ?? throw new NotFoundException("User", storedToken.UserId);

        if (user.Status != UserStatus.Active)
        {
            throw new BadRequestException("Tài khoản đã bị khóa hoặc chưa kích hoạt.");
        }

        storedToken.IsUsed = true;
        await _refreshTokenRepository.UpdateAsync(storedToken, cancellationToken);

        var roles = user.UserRoles.Select(ur => ur.Role.Name).ToList();
        var permissions = (await _permissionRepository.GetPermissionsByUserIdAsync(user.Id, cancellationToken))
            .Select(p => p.Code).Distinct().ToList();

        var authResult = await _jwtTokenService.GenerateTokensAsync(user, roles, permissions, cancellationToken);

        return new TokenDto
        {
            AccessToken = authResult.AccessToken,
            RefreshToken = authResult.RefreshToken,
            TokenType = authResult.TokenType,
            ExpiresIn = authResult.ExpiresIn
        };
    }
}
