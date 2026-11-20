using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.Industries.Commands.UpdateIndustry;

public class UpdateIndustryCommandHandler(IIndustryRepository industryRepository, IUnitOfWork unitOfWork)
    : IRequestHandler<UpdateIndustryCommand, AppResponse>
{
    public Task<AppResponse> Handle(UpdateIndustryCommand request, CancellationToken cancellationToken) =>
        unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var industry = await industryRepository.GetForUpdateAsync(request.Id, ct);
            if (industry == null)
                return AppResponse.Fail(MessageConstants.Industry.NotFound, statusCode: HttpStatusCode.NotFound);

            if (industry.Code != request.Code && await industryRepository.CodeExistsAsync(request.Code, request.Id, ct))
                return AppResponse.Fail(MessageConstants.Industry.AlreadyExists, statusCode: HttpStatusCode.Conflict);

            request.ApplyTo(industry);
            return AppResponse.Success(MessageConstants.Industry.UpdatedSuccessfully);
        }, cancellationToken: cancellationToken);
}
