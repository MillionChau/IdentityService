using Identity.Application.Common.Exceptions;
using Identity.Application.Common.Interfaces;
using Identity.Domain.Contracts;
using Identity.Domain.Enums;
using MediatR;

namespace Identity.Application.Features.Users.Commands.LockUser;

public record LockUserCommand(Guid Id) : IRequest<bool>;

public class LockUserCommandHandler : IRequestHandler<LockUserCommand, bool>
{
    private static readonly Guid RootAdminUserId = Guid.Parse("00000000-0000-0000-0000-000000000001");

    private readonly IUserRepository _userRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IUnitOfWork _unitOfWork;

    public LockUserCommandHandler(IUserRepository userRepository, ICurrentUserService currentUserService, IUnitOfWork unitOfWork)
    {
        _userRepository = userRepository;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
    }

    public async Task<bool> Handle(LockUserCommand request, CancellationToken cancellationToken)
    {
        if (request.Id == RootAdminUserId)
        {
            throw new BadRequestException("Không thể khóa tài khoản Quản trị viên tối cao (Root Admin).");
        }

        if (_currentUserService.UserId.HasValue && _currentUserService.UserId.Value == request.Id)
        {
            throw new BadRequestException("Không thể tự khóa tài khoản của chính mình.");
        }

        var user = await _userRepository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException("User", request.Id);

        user.Status = UserStatus.Locked;
        await _userRepository.UpdateAsync(user, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return true;
    }
}
