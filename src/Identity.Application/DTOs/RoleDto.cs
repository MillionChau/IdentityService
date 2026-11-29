namespace Identity.Application.DTOs;

public class RoleDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsDefault { get; set; }
    public int UsersCount { get; set; }
    public int PermissionsCount { get; set; }
}
