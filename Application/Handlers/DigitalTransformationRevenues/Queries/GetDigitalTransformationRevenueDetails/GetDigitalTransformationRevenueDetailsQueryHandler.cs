using System.Net;
using Application.Common.Models;
using Application.Handlers.DigitalTransformationRevenues.DTOs;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.DigitalTransformationRevenues.Queries.GetDigitalTransformationRevenueDetails;

public class GetDigitalTransformationRevenueDetailsQueryHandler(
    IDigitalTransformationRevenueRepository revenueRepository)
    : IRequestHandler<GetDigitalTransformationRevenueDetailsQuery, AppResponse<DigitalTransformationRevenueResponse>>
{
    public async Task<AppResponse<DigitalTransformationRevenueResponse>> Handle(
        GetDigitalTransformationRevenueDetailsQuery request,
        CancellationToken cancellationToken)
    {
        var item = await revenueRepository.FirstOrDefaultAsync(
            selector: x => new DigitalTransformationRevenueResponse
            {
                Id = x.Id,
                ProvinceId = x.ProvinceId,
                ProvinceCode = x.Province.Code,
                ProvinceName = x.Province.Name,
                PeriodStart = x.PeriodStart,
                Revenue = x.Revenue,
                Notes = x.Notes,
                CreatedAt = x.CreatedAt,
                UpdatedAt = x.LastModifiedAt
            },
            predicate: x => x.Id == request.Id,
            asNoTracking: true,
            cancellationToken: cancellationToken);

        if (item == null)
        {
            return AppResponse<DigitalTransformationRevenueResponse>.Fail(
                "Không tìm thấy bản ghi doanh thu chuyển đổi số.",
                statusCode: HttpStatusCode.NotFound);
        }

        return AppResponse<DigitalTransformationRevenueResponse>.Success(item);
    }
}
