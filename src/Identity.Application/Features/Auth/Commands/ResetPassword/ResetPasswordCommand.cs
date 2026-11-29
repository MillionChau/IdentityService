using System.Security.Cryptography;
using System.Text;
using FluentValidation;
using Identity.Application.Common.Exceptions;
using Identity.Application.Common.Interfaces;
using Identity.Domain.Contracts;
using MediatR;

namespace Identity.Application.Features.Auth.Commands.ResetPassword;

public record ResetPasswordCommand : IRequest<bool>
{
    public string Email { get; init; } = string.Empty;
    public string Token { get; init; } = string.Empty;
    public string NewPassword { get; init; } = string.Empty;
}

public class ResetPasswordCommandValidator : AbstractValidator<ResetPasswordCommand>
{
    public ResetPasswordCommandValidator()
    {
        RuleFor(v => v.Email).NotEmpty().EmailAddress();
        RuleFor(v => v.Token).NotEmpty().WithMessage("Mã xác thực không được để trống.");
        RuleFor(v => v.NewPassword).NotEmpty().MinimumLength(6).WithMessage("Mật khẩu mới tối thiểu 6 ký tự.");
    }
}

public class ResetPasswordCommandHandler : IRequestHandler<ResetPasswordCommand, bool>
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IRedisCacheService _redisCacheService;

    public ResetPasswordCommandHandler(
        IUserRepository userRepository,
        IPasswordHasher passwordHasher,
        IUnitOfWork unitOfWork,
        IRedisCacheService redisCacheService)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _unitOfWork = unitOfWork;
        _redisCacheService = redisCacheService;
    }

    public async Task<bool> Handle(ResetPasswordCommand request, CancellationToken cancellationToken)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var cacheKey = $"pwd_reset:{email}";

        var storedHash = await _redisCacheService.GetAsync<string>(cacheKey, cancellationToken);
        if (string.IsNullOrWhiteSpace(storedHash))
        {
            throw new BadRequestException("Mã xác thực khôi phục mật khẩu không hợp lệ hoặc đã hết hạn.");
        }

        var providedHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(request.Token.Trim())));
        var storedBytes = Encoding.UTF8.GetBytes(storedHash);
        var providedBytes = Encoding.UTF8.GetBytes(providedHash);

        if (storedBytes.Length != providedBytes.Length ||
            !CryptographicOperations.FixedTimeEquals(storedBytes, providedBytes))
        {
            throw new BadRequestException("Mã xác thực khôi phục mật khẩu không hợp lệ hoặc đã hết hạn.");
        }

        var user = await _userRepository.GetByEmailAsync(email, cancellationToken)
            ?? throw new NotFoundException("User", email);

        user.PasswordHash = _passwordHasher.HashPassword(request.NewPassword);
        await _userRepository.UpdateAsync(user, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _redisCacheService.RemoveAsync(cacheKey, cancellationToken);

        return true;
    }
}
