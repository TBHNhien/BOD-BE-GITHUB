using Application.Common.Models;
using Application.Handlers.OrgUnits.DTOs;
using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using MediatR;

namespace Application.Handlers.OrgUnits.Queries.GetOrgChart;

public class GetOrgChartQueryHandler(IOrgUnitRepository orgUnitRepository)
    : IRequestHandler<GetOrgChartQuery, AppResponse<List<OrgChartNodeDto>>>
{
    public async Task<AppResponse<List<OrgChartNodeDto>>> Handle(
        GetOrgChartQuery request,
        CancellationToken cancellationToken)
    {
        var units = await orgUnitRepository.GetAllAsync(
            predicate: x => request.IncludeInactive || x.IsActive,
            orderBy: q => q.OrderBy(x => x.DisplayOrder).ThenBy(x => x.Id),
            asNoTracking: true,
            cancellationToken: cancellationToken);

        return AppResponse<List<OrgChartNodeDto>>.Success(BuildTree(units));
    }

    private static List<OrgChartNodeDto> BuildTree(List<OrgUnit> units)
    {
        if (units.Count == 0)
            return [];

        var byId = units.ToDictionary(u => u.Id);
        var childrenByParent = new Dictionary<ulong, List<OrgUnit>>();
        var roots = new List<OrgUnit>();

        foreach (var unit in units)
        {
            if (unit.ParentId.HasValue
                && unit.ParentId.Value != unit.Id
                && byId.ContainsKey(unit.ParentId.Value))
            {
                if (!childrenByParent.TryGetValue(unit.ParentId.Value, out var list))
                {
                    list = [];
                    childrenByParent[unit.ParentId.Value] = list;
                }
                list.Add(unit);
            }
            else
            {
                roots.Add(unit);
            }
        }

        var visited = new HashSet<ulong>();
        var result = new List<OrgChartNodeDto>();

        foreach (var root in roots)
        {
            if (!visited.Contains(root.Id))
                result.Add(BuildNode(root, level: 0, childrenByParent, visited));
        }

        // Guard against any disconnected cycles.
        foreach (var unit in units)
        {
            if (!visited.Contains(unit.Id))
                result.Add(BuildNode(unit, level: 0, childrenByParent, visited));
        }

        return result;
    }

    private static OrgChartNodeDto BuildNode(
        OrgUnit unit,
        int level,
        Dictionary<ulong, List<OrgUnit>> childrenByParent,
        HashSet<ulong> visited)
    {
        visited.Add(unit.Id);

        var node = new OrgChartNodeDto
        {
            Id = unit.Id,
            Code = unit.Code,
            Name = unit.Name,
            NameEn = unit.NameEn,
            Level = level,
            ParentId = unit.ParentId,
            Headcount = unit.Headcount,
            DisplayOrder = unit.DisplayOrder,
            IsActive = unit.IsActive
        };

        if (childrenByParent.TryGetValue(unit.Id, out var children))
        {
            foreach (var child in children)
            {
                if (!visited.Contains(child.Id))
                    node.Children.Add(BuildNode(child, level + 1, childrenByParent, visited));
            }
        }

        node.SubtreeHeadcount = unit.Headcount + node.Children.Sum(c => c.SubtreeHeadcount);
        return node;
    }
}
