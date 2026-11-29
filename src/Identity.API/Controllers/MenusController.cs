using Identity.Application.Common.Interfaces;
using Identity.Application.Common.Models;
using Identity.Application.DTOs;
using Identity.Application.Features.Menus.Commands;
using Identity.Application.Features.Menus.Queries.GetMenuTree;
using Identity.Application.Features.Menus.Queries.GetUserMenus;
using Identity.Application.Features.Permissions.Commands;
using Identity.Application.Features.Permissions.Queries.GetUserPermissions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Identity.API.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public class MenusController : ApiControllerBase
{
    private readonly ICurrentUserService _currentUserService;

    public MenusController(ICurrentUserService currentUserService)
    {
        _currentUserService = currentUserService;
    }

    private bool CanAccessUser(Guid targetUserId)
        => _currentUserService.UserId == targetUserId || User.IsInRole("Admin");

    /// <summary>
    /// Lấy danh sách menu điều hướng cho người dùng (Tương thích endpoint menu-for-user)
    /// </summary>
    [HttpGet("for-user/{userId:guid}")]
    [Authorize]
    [ProducesResponseType(typeof(ResponseModel<IReadOnlyList<MenuDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMenusForUser(Guid userId, CancellationToken cancellationToken)
    {
        if (!CanAccessUser(userId)) return Forbid();
        var menus = await Mediator.Send(new GetUserMenusQuery(userId), cancellationToken);
        return Ok(ResponseModel<IReadOnlyList<MenuDto>>.Success(menus));
    }

    /// <summary>
    /// Lấy danh sách quyền của người dùng
    /// </summary>
    [HttpGet("permissions/for-user/{userId:guid}")]
    [Authorize]
    [ProducesResponseType(typeof(ResponseModel<IReadOnlyList<PermissionDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPermissionsForUser(Guid userId, CancellationToken cancellationToken)
    {
        if (!CanAccessUser(userId)) return Forbid();
        var permissions = await Mediator.Send(new GetUserPermissionsQuery(userId), cancellationToken);
        return Ok(ResponseModel<IReadOnlyList<PermissionDto>>.Success(permissions));
    }

    /// <summary>
    /// Lấy toàn bộ cây chức năng và thao tác con (Admin)
    /// </summary>
    [HttpGet("tree")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ResponseModel<IReadOnlyList<MenuDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMenuTree(CancellationToken cancellationToken)
    {
        var tree = await Mediator.Send(new GetMenuTreeQuery(), cancellationToken);
        return Ok(ResponseModel<IReadOnlyList<MenuDto>>.Success(tree));
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ResponseModel<MenuDto>), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateMenu([FromBody] CreateMenuCommand command, CancellationToken cancellationToken)
    {
        var menu = await Mediator.Send(command, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ResponseModel<MenuDto>.Success(menu, "Tạo chức năng thành công."));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ResponseModel<MenuDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateMenu(Guid id, [FromBody] UpdateMenuCommand command, CancellationToken cancellationToken)
    {
        var menu = await Mediator.Send(command with { Id = id }, cancellationToken);
        return Ok(ResponseModel<MenuDto>.Success(menu, "Cập nhật chức năng thành công."));
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ResponseModel<bool>), StatusCodes.Status200OK)]
    public async Task<IActionResult> DeleteMenu(Guid id, CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new DeleteMenuCommand(id), cancellationToken);
        return Ok(ResponseModel<bool>.Success(result, "Xóa chức năng thành công."));
    }

    [HttpPost("{menuId:guid}/actions")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ResponseModel<PermissionDto>), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateAction(Guid menuId, [FromBody] CreateMenuActionCommand command, CancellationToken cancellationToken)
    {
        var action = await Mediator.Send(command with { MenuId = menuId }, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ResponseModel<PermissionDto>.Success(action, "Tạo thao tác thành công."));
    }

    [HttpPut("actions/{id:guid}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ResponseModel<PermissionDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateAction(Guid id, [FromBody] UpdateMenuActionCommand command, CancellationToken cancellationToken)
    {
        var action = await Mediator.Send(command with { Id = id }, cancellationToken);
        return Ok(ResponseModel<PermissionDto>.Success(action, "Cập nhật thao tác thành công."));
    }

    [HttpDelete("actions/{id:guid}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ResponseModel<bool>), StatusCodes.Status200OK)]
    public async Task<IActionResult> DeleteAction(Guid id, CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new DeleteMenuActionCommand(id), cancellationToken);
        return Ok(ResponseModel<bool>.Success(result, "Xóa thao tác thành công."));
    }

    [HttpGet("permissions/by-role/{roleId:guid}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ResponseModel<IReadOnlyList<Guid>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPermissionsByRole(Guid roleId, CancellationToken cancellationToken)
    {
        var ids = await Mediator.Send(new GetRolePermissionsQuery(roleId), cancellationToken);
        return Ok(ResponseModel<IReadOnlyList<Guid>>.Success(ids));
    }

    [HttpPut("permissions/by-role/{roleId:guid}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ResponseModel<bool>), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdatePermissionsByRole(Guid roleId, [FromBody] UpdateRolePermissionsRequest request, CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new UpdateRolePermissionsCommand
        {
            RoleId = roleId,
            PermissionIds = request.PermissionIds ?? new List<Guid>()
        }, cancellationToken);

        return Ok(ResponseModel<bool>.Success(result, "Cập nhật phân quyền nhóm người dùng thành công."));
    }

    public record UpdateRolePermissionsRequest(List<Guid>? PermissionIds);
}
