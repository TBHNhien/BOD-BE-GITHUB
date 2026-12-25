using Application.Common.Models;
using Application.Handlers.DigitalTransformationRevenues.DTOs;
using Application.Interfaces.Repositories.System;
using MediatR;

namespace Application.Handlers.DigitalTransformationRevenues.Queries.GetDigitalTransformationProvinces;

public class GetDigitalTransformationProvincesQueryHandler(
    IVietnamProvinceRepository provinceRepository)
    : IRequestHandler<GetDigitalTransformationProvincesQuery, AppResponse<List<DigitalTransformationProvinceConfigItemDto>>>
{
    public async Task<AppResponse<List<DigitalTransformationProvinceConfigItemDto>>> Handle(
        GetDigitalTransformationProvincesQuery request,
        CancellationToken cancellationToken)
    {
        var selectedOnly = request.SelectedOnly == true;

        var items = await provinceRepository.GetAllAsync(
            selector: p => new DigitalTransformationProvinceConfigItemDto
            {
                ProvinceId = p.Id,
                ProvinceCode = p.Code,
                ProvinceName = p.Name,
                ProvinceType = p.Type,
                IsSelected = p.IsDigitalTransformationFeatured
            },
            predicate: selectedOnly ? p => p.IsDigitalTransformationFeatured : null,
            orderBy: q => q.OrderBy(p => p.Name).ThenBy(p => p.Id),
            asNoTracking: true,
            cancellationToken: cancellationToken);

        return AppResponse<List<DigitalTransformationProvinceConfigItemDto>>.Success(items);
    }
}
