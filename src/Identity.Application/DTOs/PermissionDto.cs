using Identity.Domain.Enums;

namespace Identity.Application.DTOs;

public class PermissionDto
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Module { get; set; }
    public PermissionType Type { get; set; }
    public Guid? MenuId { get; set; }
}
