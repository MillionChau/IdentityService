using AutoMapper;
using Identity.Application.Common.Exceptions;
using Identity.Application.Common.Interfaces;
using Identity.Application.Common.Mappings;
using Identity.Application.Features.Users.Commands.AssignUserRole;
using Identity.Domain.Contracts;
using Identity.Domain.Entities;
using Identity.Domain.Enums;
using Moq;
using Xunit;

namespace Identity.UnitTests.Features.Users;

public class AssignUserRoleCommandHandlerTests
{
    private readonly Mock<IUserRepository> _userRepoMock;
    private readonly Mock<IRoleRepository> _roleRepoMock;
    private readonly Mock<ICurrentUserService> _currentUserMock;
    private readonly Mock<IRedisCacheService> _redisMock;
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly IMapper _mapper;
    private readonly AssignUserRoleCommandHandler _handler;

    public AssignUserRoleCommandHandlerTests()
    {
        _userRepoMock = new Mock<IUserRepository>();
        _roleRepoMock = new Mock<IRoleRepository>();
        _currentUserMock = new Mock<ICurrentUserService>();
        _redisMock = new Mock<IRedisCacheService>();
        _unitOfWorkMock = new Mock<IUnitOfWork>();

        var config = new MapperConfiguration(cfg => cfg.AddProfile<MappingProfile>());
        _mapper = config.CreateMapper();

        _handler = new AssignUserRoleCommandHandler(
            _userRepoMock.Object,
            _roleRepoMock.Object,
            _currentUserMock.Object,
            _redisMock.Object,
            _unitOfWorkMock.Object,
            _mapper);
    }

    [Fact]
    public async Task Handle_ValidModeratorAssignment_ShouldReplaceRoleAndClearCache()
    {
        var adminId = Guid.NewGuid();
        var targetUserId = Guid.NewGuid();
        var modRole = new Role { Id = Guid.NewGuid(), Name = "Moderator" };
        var targetUser = new User
        {
            Id = targetUserId,
            UserName = "dev_user",
            Email = "dev@devradar.io",
            PrimaryProvider = AuthProvider.Local
        };
        var updatedUser = new User
        {
            Id = targetUserId,
            UserName = "dev_user",
            Email = "dev@devradar.io",
            UserRoles = new List<UserRole> { new() { UserId = targetUserId, RoleId = modRole.Id, Role = modRole } }
        };

        _currentUserMock.Setup(c => c.UserId).Returns(adminId);
        _userRepoMock.SetupSequence(r => r.GetUserWithRolesAndPermissionsAsync(targetUserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(targetUser)
            .ReturnsAsync(updatedUser);
        _roleRepoMock.Setup(r => r.GetByNameAsync("Moderator", It.IsAny<CancellationToken>()))
            .ReturnsAsync(modRole);

        var result = await _handler.Handle(new AssignUserRoleCommand { UserId = targetUserId, RoleName = "Moderator" }, CancellationToken.None);

        Assert.Single(result.Roles);
        Assert.Equal("Moderator", result.Roles[0]);
        _roleRepoMock.Verify(r => r.ReplaceUserRoleAsync(targetUserId, modRole.Id, It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        _redisMock.Verify(c => c.RemoveAsync($"user:profile:{targetUserId}", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_AssignGuestRole_ShouldThrowBadRequestException()
    {
        var adminId = Guid.NewGuid();
        var targetUserId = Guid.NewGuid();
        _currentUserMock.Setup(c => c.UserId).Returns(adminId);
        _userRepoMock.Setup(r => r.GetUserWithRolesAndPermissionsAsync(targetUserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new User { Id = targetUserId, UserName = "u1" });
        _roleRepoMock.Setup(r => r.GetByNameAsync("Guest", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Role { Id = Guid.NewGuid(), Name = "Guest" });

        await Assert.ThrowsAsync<BadRequestException>(() =>
            _handler.Handle(new AssignUserRoleCommand { UserId = targetUserId, RoleName = "Guest" }, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_AssignGithubDeveloperWithoutGithubLogin_ShouldThrowBadRequestException()
    {
        var adminId = Guid.NewGuid();
        var targetUserId = Guid.NewGuid();
        _currentUserMock.Setup(c => c.UserId).Returns(adminId);
        _userRepoMock.Setup(r => r.GetUserWithRolesAndPermissionsAsync(targetUserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new User { Id = targetUserId, UserName = "local_user", PrimaryProvider = AuthProvider.Local });
        _roleRepoMock.Setup(r => r.GetByNameAsync("GithubDeveloper", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Role { Id = Guid.NewGuid(), Name = "GithubDeveloper" });

        await Assert.ThrowsAsync<BadRequestException>(() =>
            _handler.Handle(new AssignUserRoleCommand { UserId = targetUserId, RoleName = "GithubDeveloper" }, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_ChangeOwnRole_ShouldThrowBadRequestException()
    {
        var adminId = Guid.NewGuid();
        _currentUserMock.Setup(c => c.UserId).Returns(adminId);

        await Assert.ThrowsAsync<BadRequestException>(() =>
            _handler.Handle(new AssignUserRoleCommand { UserId = adminId, RoleName = "Member" }, CancellationToken.None));
    }
}
