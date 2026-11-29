using AutoMapper;
using Identity.Application.Common.Exceptions;
using Identity.Application.DTOs;
using Identity.Domain.Contracts;
using Identity.Domain.Entities;
using MediatR;

namespace Identity.Application.Features.Menus.Queries.GetMenuTree;

public record GetMenuTreeQuery : IRequest<IReadOnlyList<MenuDto>>;

public class GetMenuTreeQueryHandler : IRequestHandler<GetMenuTreeQuery, IReadOnlyList<MenuDto>>
{
    private readonly IMenuRepository _menuRepository;
    private readonly IMapper _mapper;

    public GetMenuTreeQueryHandler(IMenuRepository menuRepository, IMapper mapper)
    {
        _menuRepository = menuRepository;
        _mapper = mapper;
    }

    public async Task<IReadOnlyList<MenuDto>> Handle(GetMenuTreeQuery request, CancellationToken cancellationToken)
    {
        var menus = await _menuRepository.GetMenuTreeWithActionsAsync(cancellationToken);
        return _mapper.Map<IReadOnlyList<MenuDto>>(menus);
    }
}
