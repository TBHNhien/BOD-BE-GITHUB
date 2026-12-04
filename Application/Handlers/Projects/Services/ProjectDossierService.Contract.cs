using Application.Common.Constants;
using Application.Handlers.Projects.DTOs;
using Domain.Enums;

namespace Application.Handlers.Projects.Services;

public partial class ProjectDossierService
{
    public Task<ProjectDossierMutationResponse> ActOnContractAsync(ProjectContractActionRequest r, CancellationToken ct) =>
        ExecuteAsync(r, async (s, actor, token) =>
        {
            var c = Contract(s);
            if (r.Correct)
            {
                RequireReason(r.Reason);
                if (r.Specifies(nameof(r.ContractValue))) c.ContractValue = r.ContractValue ?? throw Invalid(MessageConstants.ProjectDossier.ContractValueRequired);
                if (r.Specifies(nameof(r.TaxAmount))) c.TaxAmount = r.TaxAmount;
                if (r.Specifies(nameof(r.ContractNumber))) c.ContractNumber = Text(r.ContractNumber) ?? throw Invalid(MessageConstants.ProjectDossier.ContractNumberRequired);
                if (r.Specifies(nameof(r.Name))) c.Name = Text(r.Name) ?? throw Invalid(MessageConstants.ProjectDossier.ContractNameRequired);
                if (r.Specifies(nameof(r.SignedDate))) c.SignedDate = r.SignedDate;
                if (r.Specifies(nameof(r.EffectiveDate))) c.EffectiveDate = r.EffectiveDate;
                if (r.Specifies(nameof(r.ExpiryDate))) c.ExpiryDate = r.ExpiryDate;
                if (r.Specifies(nameof(r.PaymentTerms))) c.PaymentTerms = Text(r.PaymentTerms);
                c.LastCorrectionReason = Text(r.Reason);
            }
            else if (r.Status.HasValue && c.Status != ProjectContractStatus.DRAFT)
            {
                RequireReason(r.Reason);
                if (c.Status == ProjectContractStatus.DRAFT || r.Status == ProjectContractStatus.DRAFT)
                    throw Conflict(MessageConstants.ProjectDossier.ContractDraftTransitionNotAllowed);
                c.Status = r.Status.Value; c.LastCorrectionReason = Text(r.Reason);
                if (r.EffectiveDate.HasValue) c.EffectiveDate = r.EffectiveDate;
            }
            else
            {
                if (c.Status != ProjectContractStatus.DRAFT) throw Conflict(MessageConstants.ProjectDossier.ContractAlreadySigned);
                c.SignedDate = r.SignedDate; c.EffectiveDate = r.EffectiveDate ?? c.EffectiveDate;
                c.ExpiryDate = r.ExpiryDate ?? c.ExpiryDate;
                c.Status = r.Status ?? ProjectContractStatus.SIGNED;
                if (c.Status == ProjectContractStatus.EFFECTIVE && (c.EffectiveDate == null || c.EffectiveDate > Today))
                    throw Invalid(MessageConstants.ProjectDossier.ContractEffectiveDateNotReached);
            }
            if (c.Status != ProjectContractStatus.DRAFT)
            {
                if (c.Status == ProjectContractStatus.EFFECTIVE && (c.EffectiveDate == null || c.EffectiveDate > Today))
                    throw Invalid(MessageConstants.ProjectDossier.ContractEffectiveDateNotReached);
                SignedDate(c.SignedDate);
                if (c.EffectiveDate < c.SignedDate || c.ExpiryDate < (c.EffectiveDate ?? c.SignedDate))
                    throw Invalid(MessageConstants.ProjectDossier.ContractDateOrderInvalid);
                Evidence(c.Files.Any(f => f.FileRole == ProjectDocumentFileRole.SIGNED_COPY),
                    r.Specifies(nameof(r.MissingSignedCopyReason)) ? r.MissingSignedCopyReason : c.MissingSignedCopyReason);
            }
            if (r.Specifies(nameof(r.OurSignerName))) c.OurSignerName = Text(r.OurSignerName);
            if (r.Specifies(nameof(r.OurSignerTitle))) c.OurSignerTitle = Text(r.OurSignerTitle);
            if (r.Specifies(nameof(r.CustomerSignerName))) c.CustomerSignerName = Text(r.CustomerSignerName);
            if (r.Specifies(nameof(r.CustomerSignerTitle))) c.CustomerSignerTitle = Text(r.CustomerSignerTitle);
            if (r.Specifies(nameof(r.MissingSignedCopyReason))) c.MissingSignedCopyReason = Text(r.MissingSignedCopyReason);
            c.ConfirmedAt = Now; c.ConfirmedByUserId = actor;
            ValidateTerms(s);
            await RefreshFinanceAsync(s, r.Correct ? ProjectFinanceUpdateOrigin.CORRECTION : ProjectFinanceUpdateOrigin.CONTRACT,
                actor, token, reason: r.Reason);
            return new(c.Id, 0, c.Status.ToString());
        }, ct);
}
