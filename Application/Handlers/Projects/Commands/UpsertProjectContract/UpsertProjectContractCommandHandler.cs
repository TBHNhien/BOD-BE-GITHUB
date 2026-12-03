using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Application.Handlers.Projects.Services;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Services;
using Domain.Entities.Business;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.Projects.Commands.UpsertProjectContract;

public class UpsertProjectContractCommandHandler(
    IProjectRepository projects, IUnitOfWork unitOfWork, ProjectFinanceRollup rollup, IDateTimeService clock, IProjectDossierRepository dossier)
    : IRequestHandler<UpsertProjectContractCommand, AppResponse<ProjectContractResponse>>
{
    public Task<AppResponse<ProjectContractResponse>> Handle(UpsertProjectContractCommand request, CancellationToken cancellationToken) =>
        unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var project = await projects.GetForUpdateAsync(request.ProjectId, false, false, ct);
            if (project == null)
                return AppResponse<ProjectContractResponse>.Fail(MessageConstants.Project.NotFound, statusCode: HttpStatusCode.NotFound);
            Application.Common.Helpers.ProjectRevisionGuard.Check(project, request.ExpectedProjectRevision);

            var contract = await projects.GetContractAsync(project.Id, ct, tracked: true);
            if (request.Status != nameof(ProjectContractStatus.DRAFT) || contract is { Status: not ProjectContractStatus.DRAFT })
                return AppResponse<ProjectContractResponse>.Fail("Hợp đồng đã xác nhận được điều chỉnh qua nghiệp vụ riêng. Dùng /contract/sign để ghi nhận ký.", statusCode: HttpStatusCode.Conflict);
            var today = DateOnly.FromDateTime(clock.SeaNow);
            if (request.SignedDate > today && request.Status != nameof(ProjectContractStatus.DRAFT))
                return AppResponse<ProjectContractResponse>.Fail(MessageConstants.Project.ContractSignedDateRequired);

            if (contract != null && contract.Status != ProjectContractStatus.DRAFT &&
                request.Status == nameof(ProjectContractStatus.DRAFT))
                return AppResponse<ProjectContractResponse>.Fail(MessageConstants.Project.ContractDraftConflict, statusCode: HttpStatusCode.Conflict);

            var isNewContract = contract == null;
            if (request.OwnerUserId.HasValue && !await dossier.UserExistsAsync(request.OwnerUserId.Value, ct))
                return AppResponse<ProjectContractResponse>.Fail("Người phụ trách hợp đồng không tồn tại.");
            var currencyChanged = contract?.Currency != request.Currency;
            if (currencyChanged &&
                await projects.AnyAsync(p => p.Id == project.Id &&
                    (p.Finances.Any(f => !isNewContract || f.Currency != request.Currency) ||
                     (!isNewContract && p.Phases.Any(phase => phase.Finances.Any()))), ct))
                return AppResponse<ProjectContractResponse>.Fail(MessageConstants.Project.ContractCurrencyLocked, statusCode: HttpStatusCode.Conflict);

            var financialChange = currencyChanged || contract?.ContractValue != request.ContractValue;
            if (contract == null)
            {
                contract = new ProjectContract { Id = project.Id };
                projects.AddContract(contract);
            }
            request.ApplyTo(contract);

            if (financialChange)
                await rollup.RefreshAsync(project, contract, ct, contractTermsChanged: true);
            await projects.SaveChangesAsync(ct);
            project.Revision++;
            return AppResponse<ProjectContractResponse>.Success(ProjectContractResponse.From(contract));
        }, cancellationToken: cancellationToken);
}
