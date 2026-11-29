using Identity.API.Controllers;
using Identity.Application.Common.Interfaces;
using Identity.Application.Common.Models;
using Identity.Application.DTOs;
using Identity.Application.Features.Privacy.Commands.UpdateUserPrivacy;
using Identity.Application.Features.Privacy.Queries.GetMyPrivacySettings;
using Identity.Application.Features.Roles.Commands;
using Identity.Application.Features.Users.Commands.AssignUserRole;
using Identity.Application.Features.Users.Commands.LockUser;
using Identity.Application.Features.Users.Commands.UnlockUser;
using Identity.Application.Features.Users.Queries.GetRoles;
using Identity.Application.Features.Users.Queries.GetUserPublicProfile;
using Identity.Application.Features.Users.Queries.GetUsersByFilter;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Identity.UnitTests.Controllers;

public class UsersAndRolesControllerTests
{
    private readonly Mock<ISender> _mediatorMock = new();
    private readonly Mock<ICurrentUserService> _currentUserMock = new();

    private T AttachMediator<T>(T controller) where T : ControllerBase
    {
        var services = new ServiceCollection();
        services.AddSingleton(_mediatorMock.Object);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { RequestServices = services.BuildServiceProvider() }
        };
        return controller;
    }

    [Fact]
    public async Task GetUsers_ReturnsOkWithFilteredUsers()
    {
        _mediatorMock
            .Setup(m => m.Send(It.IsAny<GetUsersByFilterQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<UserDto> { new() { Id = Guid.NewGuid(), UserName = "alice" } });

        var controller = AttachMediator(new UsersController(_currentUserMock.Object));
        var result = await controller.GetUsers("alice", null, null, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        var body = Assert.IsType<ResponseModel<IReadOnlyList<UserDto>>>(ok.Value);
        Assert.Single(body.Data!);
    }

    [Fact]
    public async Task GetUserPublicProfile_ReturnsOkWithPublicProfile()
    {
        var targetId = Guid.NewGuid();
        _mediatorMock
            .Setup(m => m.Send(It.Is<GetUserPublicProfileQuery>(q => q.Id == targetId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PublicUserProfileDto { Id = targetId, UserName = "alice", IsProfilePublic = true });

        var controller = AttachMediator(new UsersController(_currentUserMock.Object));
        var result = await controller.GetUserPublicProfile(targetId, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        var body = Assert.IsType<ResponseModel<PublicUserProfileDto>>(ok.Value);
        Assert.Equal(targetId, body.Data!.Id);
    }

    [Fact]
    public async Task LockAndUnlockUser_ReturnOk()
    {
        var targetId = Guid.NewGuid();
        _mediatorMock.Setup(m => m.Send(It.Is<LockUserCommand>(c => c.Id == targetId), It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _mediatorMock.Setup(m => m.Send(It.Is<UnlockUserCommand>(c => c.Id == targetId), It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var controller = AttachMediator(new UsersController(_currentUserMock.Object));

        var lockResult = await controller.LockUser(targetId, CancellationToken.None);
        var unlockResult = await controller.UnlockUser(targetId, CancellationToken.None);

        Assert.IsType<OkObjectResult>(lockResult);
        Assert.IsType<OkObjectResult>(unlockResult);
    }

    [Fact]
    public async Task GetMyPrivacySettings_ReturnsOk()
    {
        _mediatorMock
            .Setup(m => m.Send(It.IsAny<GetMyPrivacySettingsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserPrivacySettingDto { IsProfilePublic = true, ShowEmail = false });

        var controller = AttachMediator(new UsersController(_currentUserMock.Object));
        var result = await controller.GetMyPrivacySettings(CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        var body = Assert.IsType<ResponseModel<UserPrivacySettingDto>>(ok.Value);
        Assert.True(body.Data!.IsProfilePublic);
    }

    [Fact]
    public async Task UpdateMyPrivacySettings_WhenAuthenticated_ReturnsOk()
    {
        var userId = Guid.NewGuid();
        _currentUserMock.Setup(u => u.UserId).Returns(userId);
        _mediatorMock
            .Setup(m => m.Send(It.IsAny<UpdateUserPrivacyCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserPrivacySettingDto { IsProfilePublic = true, ShowEmail = false });

        var controller = AttachMediator(new UsersController(_currentUserMock.Object));
        var result = await controller.UpdateMyPrivacySettings(
            new UpdateUserPrivacySettingDto { IsProfilePublic = true, ShowEmail = false },
            CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        var body = Assert.IsType<ResponseModel<UserPrivacySettingDto>>(ok.Value);
        Assert.True(body.Data!.IsProfilePublic);
    }

    [Fact]
    public async Task AssignUserRole_DispatchesCommandWithRouteId()
    {
        var targetId = Guid.NewGuid();
        _mediatorMock
            .Setup(m => m.Send(It.Is<AssignUserRoleCommand>(c => c.UserId == targetId && c.RoleName == "Moderator"), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserDto { Id = targetId, UserName = "dev1" });

        var controller = AttachMediator(new UsersController(_currentUserMock.Object));
        var result = await controller.AssignUserRole(targetId, new UsersController.AssignUserRoleRequest("Moderator"), CancellationToken.None);

        Assert.IsType<OkObjectResult>(result);
    }

    [Fact]
    public async Task RolesController_GetAll_Create_Update_Delete_ReturnExpectedStatuses()
    {
        var roleId = Guid.NewGuid();
        var roleDto = new RoleDto { Id = roleId, Name = "Reviewer" };
        _mediatorMock.Setup(m => m.Send(It.IsAny<GetRolesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<RoleDto> { roleDto });
        _mediatorMock.Setup(m => m.Send(It.IsAny<CreateRoleCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(roleDto);
        _mediatorMock.Setup(m => m.Send(It.IsAny<UpdateRoleCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(roleDto);
        _mediatorMock.Setup(m => m.Send(It.Is<DeleteRoleCommand>(c => c.Id == roleId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var controller = AttachMediator(new RolesController());

        var getAll = await controller.GetAll(CancellationToken.None);
        var created = await controller.Create(new CreateRoleCommand { Name = "Reviewer" }, CancellationToken.None);
        var updated = await controller.Update(roleId, new UpdateRoleCommand { Name = "Reviewer2" }, CancellationToken.None);
        var deleted = await controller.Delete(roleId, CancellationToken.None);

        Assert.IsType<OkObjectResult>(getAll);
        var createdResult = Assert.IsType<ObjectResult>(created);
        Assert.Equal(StatusCodes.Status201Created, createdResult.StatusCode);
        Assert.IsType<OkObjectResult>(updated);
        Assert.IsType<OkObjectResult>(deleted);
    }
}
