using System.Net;
using Application.Common.Models;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.DigitalTransformationRevenues.Commands.DeleteDigitalTransformationRevenue;

public class DeleteDigitalTransformationRevenueCommandHandler(
    IDigitalTransformationRevenueRepository revenueRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<DeleteDigitalTransformationRevenueCommand, AppResponse>
{
    public Task<AppResponse> Handle(
        DeleteDigitalTransformationRevenueCommand request,
        CancellationToken cancellationToken) =>
        unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var entity = await revenueRepository.FirstOrDefaultAsync(
                predicate: x => x.Id == request.Id,
                cancellationToken: ct);

            if (entity == null)
                return AppResponse.Fail("Không tìm thấy bản ghi doanh thu chuyển đổi số.", statusCode: HttpStatusCode.NotFound);

            revenueRepository.Remove(entity);
            return AppResponse.Success("Xóa doanh thu chuyển đổi số thành công.");
        }, cancellationToken: cancellationToken);
}
