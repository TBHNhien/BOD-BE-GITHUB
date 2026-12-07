using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.CrmCustomers.Commands.UpdateCrmCustomerCode;

public class UpdateCrmCustomerCodeCommandHandler(
    IPartnerRepository partnerRepository,
    IUnitOfWork unitOfWork
) : IRequestHandler<UpdateCrmCustomerCodeCommand, AppResponse>
{
    public Task<AppResponse> Handle(
        UpdateCrmCustomerCodeCommand request,
        CancellationToken cancellationToken) =>
        unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var customer = await partnerRepository.FirstOrDefaultAsync(
                predicate: x => x.Id == request.Id && x.IsCustomer,
                cancellationToken: ct);

            if (customer == null)
                return AppResponse.Fail(MessageConstants.Partner.NotFound, statusCode: HttpStatusCode.NotFound);

            if (string.Equals(request.Code, customer.Code, StringComparison.Ordinal))
                return AppResponse.Success();

            if (await partnerRepository.CodeExistsAsync(request.Code, ct))
                return AppResponse.Fail(MessageConstants.Partner.AlreadyExists, statusCode: HttpStatusCode.Conflict);

            customer.Code = request.Code;
            return AppResponse.Success("Cập nhật mã khách hàng CRM thành công.");
        }, cancellationToken: cancellationToken);
}
