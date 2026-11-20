using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.Industries.Commands.DeleteIndustry;

public class DeleteIndustryCommandHandler(IIndustryRepository industryRepository, IUnitOfWork unitOfWork)
    : IRequestHandler<DeleteIndustryCommand, AppResponse>
{
    public Task<AppResponse> Handle(DeleteIndustryCommand request, CancellationToken cancellationToken) =>
        unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var industry = await industryRepository.GetForUpdateAsync(request.Id, ct);
            if (industry == null)
                return AppResponse.Fail(MessageConstants.Industry.NotFound, statusCode: HttpStatusCode.NotFound);

            industryRepository.Remove(industry);
            return AppResponse.Success(MessageConstants.Industry.DeletedSuccessfully);
        }, cancellationToken: cancellationToken);
}
