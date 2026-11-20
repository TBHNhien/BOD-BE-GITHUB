using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using MediatR;

namespace Application.Handlers.Industries.Commands.CreateIndustry;

public class CreateIndustryCommandHandler(IIndustryRepository industryRepository, IUnitOfWork unitOfWork)
    : IRequestHandler<CreateIndustryCommand, AppResponse>
{
    public async Task<AppResponse> Handle(CreateIndustryCommand request, CancellationToken cancellationToken)
    {
        if (await industryRepository.CodeExistsAsync(request.Code, cancellationToken: cancellationToken))
            return AppResponse.Fail(MessageConstants.Industry.AlreadyExists, statusCode: HttpStatusCode.Conflict);

        var industry = new Industry();
        request.ApplyTo(industry);

        await unitOfWork.ExecuteInTransactionAsync(ct =>
        {
            industryRepository.Add(industry);
            // Persist the generated ID before the unit of work flushes the updated audit logs.
            return industryRepository.SaveChangesAsync(ct);
        }, cancellationToken: cancellationToken);

        return AppResponse.Success(MessageConstants.Industry.CreatedSuccessfully);
    }
}
