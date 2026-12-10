using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Application.Handlers.Projects.Services;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Repositories.System;
using Domain.Entities.Business;
using Domain.Exceptions;
using MediatR;
namespace Application.Handlers.Projects.Commands.UpdateProject;

public class UpdateProjectCommandHandler(
    IProjectRepository projects, IUserRepository users, ProjectDossierService service,
    ISaasSubscriptionRepository subscriptions)
    : IRequestHandler<UpdateProjectCommand, AppResponse>
{
    public async Task<AppResponse> Handle(UpdateProjectCommand r, CancellationToken ct)
    {
        await service.ExecuteAsync(new() { ProjectId = r.Id, ExpectedProjectRevision = r.ExpectedProjectRevision, Reason = r.Reason }, async (p, token) =>
        {
            if (r.CodeSpecified && !string.Equals(r.Code, p.Code, StringComparison.Ordinal))
            {
                if (await projects.CodeExistsAsync(r.Code!, p.Id, token))
                    throw new ProjectDossierException(409, MessageConstants.Project.AlreadyExists);
                p.Code = r.Code!;
            }
            if (r.CustomerPartnerIdSpecified && r.CustomerPartnerId != p.CustomerPartnerId &&
                await subscriptions.AnyAsync(s => s.ProjectId == p.Id, token))
                throw new ProjectDossierException(409, MessageConstants.Project.UnlinkSaasSubscriptionsBeforeCustomerChange);
            if (r.CustomerPartnerId is { } c && !await projects.LockCustomerAsync(c, token)) throw new ProjectDossierException(400, MessageConstants.Project.CustomerInvalid);
            if (r.ManagerUserId is { } m && !await users.AnyAsync(x => x.Id == m, token)) throw new ProjectDossierException(400, MessageConstants.User.NotFound);
            if (r.IndustryIds is { Length: > 0 } ids && await projects.CountIndustriesAsync(ids, token) != ids.Length) throw new ProjectDossierException(400, MessageConstants.Project.IndustryNotFound);
            var hasMoney = p.Phases.Any(x => x.Finances.Count > 0) || p.Contract?.ValueReports.Count > 0 || p.ARReports.Count > 0 || p.CostBreakdowns.Count > 0;
            if (hasMoney && (r.Currency != null && r.Currency != p.Currency || r.ReceiptsIncludeVat.HasValue && r.ReceiptsIncludeVat != p.ReceiptsIncludeVat))
                throw new ProjectDossierException(409, MessageConstants.Project.ContractCurrencyLocked);
            if (r.Status != null && r.Status != p.Status && p.Status is "ACCEPTED" or "CANCELLED")
            {
                await service.RequirePermissionAsync(Permissions.Project.DocumentCorrect);
                if (string.IsNullOrWhiteSpace(r.Reason)) throw new ProjectDossierException(400, MessageConstants.ProjectDossier.CorrectionReasonRequired);
            }
            r.ApplyTo(p);
            if (!hasMoney && p.Contract != null) p.Contract.Currency = p.Currency;
            if (r.Configuration != null) { p.Configuration ??= new(); r.Configuration.ApplyTo(p.Configuration); }
            if (r.IndustryIds != null)
            {
                await projects.GetForUpdateAsync(p.Id, false, true, token);
                var wanted = r.IndustryIds.ToHashSet(); var existing = p.ProjectIndustries.Select(x => x.IndustryId).ToHashSet();
                projects.RemoveIndustryLinks(p.ProjectIndustries.Where(x => !wanted.Contains(x.IndustryId)).ToList());
                foreach (var id in wanted.Except(existing)) p.ProjectIndustries.Add(new() { ProjectId = p.Id, IndustryId = id });
            }
            await service.ApplyProjectGroupsAsync(p, r, token); projects.MarkUpdated(p);
            return (p.Id, "UPDATED", null);
        }, ct);
        return AppResponse.Success();
    }
}
