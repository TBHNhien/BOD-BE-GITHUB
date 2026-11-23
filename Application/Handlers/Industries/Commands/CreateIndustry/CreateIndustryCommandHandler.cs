using System.Net;
using Application.Common.Constants;
using Application.Common.Helpers;
using Application.Common.Models;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using MediatR;

namespace Application.Handlers.Industries.Commands.CreateIndustry;

public class CreateIndustryCommandHandler(IIndustryRepository industryRepository, IUnitOfWork unitOfWork)
    : IRequestHandler<CreateIndustryCommand, AppResponse>
{
    public Task<AppResponse> Handle(CreateIndustryCommand request, CancellationToken cancellationToken)
    {
        return unitOfWork.ExecuteWithCodeRetryAsync<Industry, AppResponse>(async ct =>
        {
            var code = await EntityCodeGenerator.GenerateAsync(request.Name, "INDUSTRY", industryRepository.CodeExistsAsync, ct);
            if (code == null)
                return AppResponse.Fail(MessageConstants.Industry.AlreadyExists, statusCode: HttpStatusCode.Conflict);

            var industry = new Industry { Code = code };
            request.ApplyTo(industry);
            industryRepository.Add(industry);
            // Persist the generated ID before the unit of work flushes the updated audit logs.
            await industryRepository.SaveChangesAsync(ct);
            return AppResponse.Success(MessageConstants.Industry.CreatedSuccessfully);
        }, cancellationToken: cancellationToken);
    }
}
