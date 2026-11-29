using Identity.Application.Common.Models;
using Identity.Application.DTOs;
using Identity.Application.Features.Roles.Commands;
using Identity.Application.Features.Users.Queries.GetRoles;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Identity.API.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize(Roles = "Admin")]
public class RolesController : ApiControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(ResponseModel<IReadOnlyList<RoleDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var roles = await Mediator.Send(new GetRolesQuery(), cancellationToken);
        return Ok(ResponseModel<IReadOnlyList<RoleDto>>.Success(roles));
    }

    [HttpPost]
    [ProducesResponseType(typeof(ResponseModel<RoleDto>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create([FromBody] CreateRoleCommand command, CancellationToken cancellationToken)
    {
        var role = await Mediator.Send(command, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ResponseModel<RoleDto>.Success(role, "Tạo nhóm người dùng thành công."));
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(ResponseModel<RoleDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateRoleCommand command, CancellationToken cancellationToken)
    {
        var role = await Mediator.Send(command with { Id = id }, cancellationToken);
        return Ok(ResponseModel<RoleDto>.Success(role, "Cập nhật nhóm người dùng thành công."));
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(typeof(ResponseModel<bool>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new DeleteRoleCommand(id), cancellationToken);
        return Ok(ResponseModel<bool>.Success(result, "Xóa nhóm người dùng thành công."));
    }
}
