using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.DigitalTransformationRevenues.DTOs;
using Application.Interfaces.Repositories.System;
using MediatR;

namespace Application.Handlers.DigitalTransformationRevenues.Commands.UpdateDigitalTransformationProvinces;

public class UpdateDigitalTransformationProvincesCommandHandler(
    IVietnamProvinceRepository provinceRepository)
    : IRequestHandler<UpdateDigitalTransformationProvincesCommand, AppResponse<List<DigitalTransformationProvinceConfigItemDto>>>
{
    public async Task<AppResponse<List<DigitalTransformationProvinceConfigItemDto>>> Handle(
        UpdateDigitalTransformationProvincesCommand request,
        CancellationToken cancellationToken)
    {
        var requestedIds = request.ProvinceIds.ToHashSet();

        var provinces = await provinceRepository.GetAllAsync(
            orderBy: q => q.OrderBy(p => p.Name).ThenBy(p => p.Id),
            asNoTracking: false,
            cancellationToken: cancellationToken);

        var existingIds = provinces.Select(p => p.Id).ToHashSet();
        if (requestedIds.Any(id => !existingIds.Contains(id)))
        {
            return AppResponse<List<DigitalTransformationProvinceConfigItemDto>>.Fail(
                MessageConstants.Partner.ProvinceNotFound,
                statusCode: HttpStatusCode.BadRequest);
        }

        var hasChanges = false;
        foreach (var province in provinces)
        {
            var shouldBeFeatured = requestedIds.Contains(province.Id);
            if (province.IsDigitalTransformationFeatured != shouldBeFeatured)
            {
                province.IsDigitalTransformationFeatured = shouldBeFeatured;
                hasChanges = true;
            }
        }

        if (hasChanges)
        {
            await provinceRepository.SaveChangesAsync(cancellationToken);
        }

        var result = provinces
            .Select(p => new DigitalTransformationProvinceConfigItemDto
            {
                ProvinceId = p.Id,
                ProvinceCode = p.Code,
                ProvinceName = p.Name,
                ProvinceType = p.Type,
                IsSelected = p.IsDigitalTransformationFeatured
            })
            .ToList();

        return AppResponse<List<DigitalTransformationProvinceConfigItemDto>>.Success(result);
    }
}
