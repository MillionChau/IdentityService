using AutoMapper;
using Identity.Application.DTOs;
using Identity.Domain.Entities;

namespace Identity.Application.Common.Mappings;

public class MappingProfile : Profile
{
    public MappingProfile()
    {
        CreateMap<User, UserDto>()
            .ForMember(d => d.Roles, opt => opt.MapFrom(s => s.UserRoles.Select(ur => ur.Role.Name)))
            .ForMember(d => d.Permissions, opt => opt.MapFrom(s => s.UserRoles.SelectMany(ur => ur.Role.RolePermissions.Select(rp => rp.Permission.Code)).Distinct()));

        CreateMap<Menu, MenuDto>()
            .ForMember(d => d.Children, opt => opt.MapFrom(s => s.Children.OrderBy(c => c.Order)))
            .ForMember(d => d.Actions, opt => opt.MapFrom(s => s.Actions.OrderBy(a => a.Code)));

        CreateMap<Permission, PermissionDto>();
        CreateMap<Role, RoleDto>()
            .ForMember(d => d.UsersCount, opt => opt.MapFrom(s => s.UserRoles.Count))
            .ForMember(d => d.PermissionsCount, opt => opt.MapFrom(s => s.RolePermissions.Count));

        CreateMap<UserPrivacySetting, UserPrivacySettingDto>();

        CreateMap<User, PublicUserProfileDto>()
            .ForMember(d => d.Roles, opt => opt.MapFrom(s => s.UserRoles.Select(ur => ur.Role.Name)));
    }
}
