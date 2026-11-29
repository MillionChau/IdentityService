using System.Security.Cryptography;
using System.Text;
using FluentValidation;
using Identity.Application.Common.Interfaces;
using Identity.Domain.Contracts;
using MediatR;

namespace Identity.Application.Features.Auth.Commands.ForgotPassword;

public record ForgotPasswordCommand : IRequest<bool>
{
    public string Email { get; init; } = string.Empty;
}

public class ForgotPasswordCommandValidator : AbstractValidator<ForgotPasswordCommand>
{
    public ForgotPasswordCommandValidator()
    {
        RuleFor(v => v.Email)
            .NotEmpty().WithMessage("Email không được để trống.")
            .EmailAddress().WithMessage("Email không đúng định dạng.");
    }
}

public class ForgotPasswordCommandHandler : IRequestHandler<ForgotPasswordCommand, bool>
{
    private readonly IUserRepository _userRepository;
    private readonly IRedisCacheService _redisCacheService;

    public ForgotPasswordCommandHandler(
        IUserRepository userRepository,
        IRedisCacheService redisCacheService)
    {
        _userRepository = userRepository;
        _redisCacheService = redisCacheService;
    }

    public async Task<bool> Handle(ForgotPasswordCommand request, CancellationToken cancellationToken)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await _userRepository.GetByEmailAsync(email, cancellationToken);
        // Trả về true để bảo mật tránh user enumeration
        if (user == null)
            return true;

        var rawToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var tokenHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawToken)));

        await _redisCacheService.SetAsync(
            $"pwd_reset:{email}",
            tokenHash,
            TimeSpan.FromMinutes(15),
            cancellationToken);

        return true;
    }
}
