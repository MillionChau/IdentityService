using Identity.API.Controllers;
using Identity.Application.Common.Interfaces;
using Identity.Application.Common.Models;
using Identity.Application.DTOs;
using Identity.Application.Features.Auth.Commands.ChangePassword;
using Identity.Application.Features.Auth.Commands.ForgotPassword;
using Identity.Application.Features.Auth.Commands.Login;
using Identity.Application.Features.Auth.Commands.RefreshToken;
using Identity.Application.Features.Auth.Commands.Register;
using Identity.Application.Features.Auth.Commands.ResetPassword;
using Identity.Application.Features.Auth.Commands.RevokeToken;
using Identity.Application.Features.Auth.Queries.GetCurrentUser;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Identity.UnitTests.Controllers;

public class AuthControllerTests
{
    private readonly Mock<ISender> _mediatorMock = new();
    private readonly Mock<ICurrentUserService> _currentUserMock = new();
    private readonly Mock<IRedisCacheService> _redisCacheMock = new();

    private AuthController CreateController(string? bearerToken = null)
    {
        var services = new ServiceCollection();
        services.AddSingleton(_mediatorMock.Object);
        var httpContext = new DefaultHttpContext
        {
            RequestServices = services.BuildServiceProvider()
        };
        if (!string.IsNullOrEmpty(bearerToken))
        {
            httpContext.Request.Headers.Authorization = $"Bearer {bearerToken}";
        }

        return new AuthController(_currentUserMock.Object, _redisCacheMock.Object)
        {
            ControllerContext = new ControllerContext { HttpContext = httpContext }
        };
    }

    [Fact]
    public async Task Login_ReturnsOkWithAuthResponse()
    {
        var auth = new AuthResponseDto
        {
            AccessToken = "access-jwt",
            RefreshToken = "refresh-jwt",
            ExpiresIn = 3600,
            User = new UserDto { Id = Guid.NewGuid(), UserName = "dev1" }
        };
        _mediatorMock.Setup(m => m.Send(It.IsAny<LoginCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(auth);

        var controller = CreateController();
        var result = await controller.Login(new LoginCommand { UserNameOrEmail = "dev1", Password = "Password123!" }, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        var body = Assert.IsType<ResponseModel<AuthResponseDto>>(ok.Value);
        Assert.True(body.Succeeded);
        Assert.Equal("access-jwt", body.Data!.AccessToken);
    }

    [Fact]
    public async Task Register_ReturnsOkWithAuthResponse()
    {
        var auth = new AuthResponseDto
        {
            AccessToken = "new-access",
            RefreshToken = "new-refresh",
            User = new UserDto { Id = Guid.NewGuid(), UserName = "newdev" }
        };
        _mediatorMock.Setup(m => m.Send(It.IsAny<RegisterCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(auth);

        var controller = CreateController();
        var result = await controller.Register(
            new RegisterCommand { UserName = "newdev", Email = "new@devradar.io", Password = "Password123!", FirstName = "New Dev" },
            CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        var body = Assert.IsType<ResponseModel<AuthResponseDto>>(ok.Value);
        Assert.True(body.Succeeded);
        Assert.Equal("newdev", body.Data!.User.UserName);
    }

    [Fact]
    public async Task RefreshToken_ReturnsOkWithNewTokenDto()
    {
        var tokenDto = new TokenDto { AccessToken = "fresh-access", RefreshToken = "fresh-refresh", ExpiresIn = 3600 };
        _mediatorMock.Setup(m => m.Send(It.IsAny<RefreshTokenCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(tokenDto);

        var controller = CreateController();
        var result = await controller.RefreshToken(new RefreshTokenCommand { RefreshToken = "old-refresh" }, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        var body = Assert.IsType<ResponseModel<TokenDto>>(ok.Value);
        Assert.Equal("fresh-access", body.Data!.AccessToken);
    }

    [Fact]
    public async Task Logout_WithoutBodyToken_ExtractsBearerHeaderToken()
    {
        _mediatorMock
            .Setup(m => m.Send(It.Is<RevokeTokenCommand>(c => c.Token == "header-jwt-token"), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var controller = CreateController("header-jwt-token");
        var result = await controller.Logout(null, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        var body = Assert.IsType<ResponseModel<bool>>(ok.Value);
        Assert.True(body.Data);
    }

    [Fact]
    public async Task GetCurrentUser_DispatchesCurrentUserClaimsAndReturnsOk()
    {
        var userId = Guid.NewGuid();
        _currentUserMock.Setup(u => u.UserId).Returns(userId);
        _currentUserMock.Setup(u => u.UserName).Returns("dev1");
        _mediatorMock
            .Setup(m => m.Send(It.Is<GetCurrentUserQuery>(q => q.UserId == userId && q.UserName == "dev1"), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserDto { Id = userId, UserName = "dev1" });

        var controller = CreateController();
        var result = await controller.GetCurrentUser(CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        var body = Assert.IsType<ResponseModel<UserDto>>(ok.Value);
        Assert.Equal(userId, body.Data!.Id);
    }

    [Fact]
    public async Task ChangePassword_ForgotPassword_And_ResetPassword_ReturnOk()
    {
        var userId = Guid.NewGuid();
        _currentUserMock.Setup(u => u.UserId).Returns(userId);
        _mediatorMock.Setup(m => m.Send(It.IsAny<ChangePasswordCommand>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _mediatorMock.Setup(m => m.Send(It.IsAny<ForgotPasswordCommand>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _mediatorMock.Setup(m => m.Send(It.IsAny<ResetPasswordCommand>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var controller = CreateController();

        var changeResult = await controller.ChangePassword(new ChangePasswordDto { CurrentPassword = "old", NewPassword = "new" }, CancellationToken.None);
        var forgotResult = await controller.ForgotPassword(new ForgotPasswordCommand { Email = "dev@devradar.io" }, CancellationToken.None);
        var resetResult = await controller.ResetPassword(new ResetPasswordCommand { Email = "dev@devradar.io", Token = "123456", NewPassword = "new" }, CancellationToken.None);

        Assert.IsType<OkObjectResult>(changeResult);
        Assert.IsType<OkObjectResult>(forgotResult);
        Assert.IsType<OkObjectResult>(resetResult);
    }
}
