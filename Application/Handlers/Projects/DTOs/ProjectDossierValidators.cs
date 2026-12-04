using Application.Common.Constants;
using FluentValidation;

namespace Application.Handlers.Projects.DTOs;

public class ProjectDossierMutationValidator : AbstractValidator<ProjectDossierMutation>
{
    public ProjectDossierMutationValidator()
    {
        RuleFor(x => x.ProjectId).InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(x => x.ExpectedProjectRevision).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Reason).ProjectText(2000);
    }
}

public class ProjectDocumentMetadataValidator : AbstractValidator<ProjectDocumentMetadataRequest>
{
    public ProjectDocumentMetadataValidator()
    {
        Include(new ProjectDossierMutationValidator());
        RuleFor(x => x.Number).ProjectText(100);
        RuleFor(x => x.Name).ProjectText(200).NotEmpty().When(x => x.Specifies(nameof(x.Name)));
        RuleFor(x => x.Summary).ProjectText(2000);
        RuleFor(x => x.OwnerUserId).InclusiveBetween(1UL, (ulong)long.MaxValue).When(x => x.OwnerUserId.HasValue);
        RuleFor(x => x.OurSignerName).ProjectText(200); RuleFor(x => x.OurSignerTitle).ProjectText(200);
        RuleFor(x => x.CustomerSignerName).ProjectText(200); RuleFor(x => x.CustomerSignerTitle).ProjectText(200);
    }
}

public class ProjectAddendumWriteValidator : AbstractValidator<ProjectAddendumWriteRequest>
{
    public ProjectAddendumWriteValidator()
    {
        Include(new ProjectDocumentMetadataValidator());
        RuleFor(x => x.Name).NotEmpty().When(x => x.AddendumId == null);
        RuleFor(x => x.ValueDelta).PrecisionScale(19, 2, true);
        RuleFor(x => x.TaxDelta).PrecisionScale(19, 2, true);
        RuleFor(x => x.ChangeSummary).ProjectText(2000);
        RuleFor(x => x.NewPaymentTerms).ProjectText(2000);
        RuleFor(x => x.AffectedScope).IsInEnum();
        RuleFor(x => x.Phases).NotNull().Must(x => x == null || x.All(p => p != null) && x.Select(p => p.PhaseId).Distinct().Count() == x.Count)
            .WithMessage(_ => MessageConstants.ProjectDossier.DuplicatePhase);
        RuleForEach(x => x.Phases).NotNull().ChildRules(p =>
        { p.RuleFor(x => x.PhaseId).InclusiveBetween(1UL, (ulong)long.MaxValue); p.RuleFor(x => x.Notes).ProjectText(2000); });
    }
}

public class ProjectSowWriteValidator : AbstractValidator<ProjectSowWriteRequest>
{
    public ProjectSowWriteValidator()
    {
        Include(new ProjectDocumentMetadataValidator());
        RuleFor(x => x.Name).NotEmpty().When(x => x.SowId == null);
        RuleFor(x => x.ScopeText).ProjectText(10000);
        RuleFor(x => x.OutOfScopeText).ProjectText(10000);
        RuleFor(x => x.DeliverablesText).ProjectText(10000);
        RuleFor(x => x.AcceptanceCriteriaText).ProjectText(10000);
        RuleFor(x => x.CustomerResponsibilitiesText).ProjectText(10000);
        RuleFor(x => x.PlannedEndDate).GreaterThanOrEqualTo(x => x.PlannedStartDate)
            .When(x => x.PlannedStartDate.HasValue && x.PlannedEndDate.HasValue);
        RuleFor(x => x.Phases).NotNull().Must(x => x == null || x.All(p => p != null) && x.Select(p => p.PhaseId).Distinct().Count() == x.Count);
        RuleForEach(x => x.Phases).NotNull().ChildRules(p =>
        { p.RuleFor(x => x.PhaseId).InclusiveBetween(1UL, (ulong)long.MaxValue); p.RuleFor(x => x.Notes).ProjectText(2000); });
    }
}

public class ProjectAcceptanceWriteValidator : AbstractValidator<ProjectAcceptanceWriteRequest>
{
    public ProjectAcceptanceWriteValidator()
    {
        Include(new ProjectDocumentMetadataValidator());
        RuleFor(x => x.Name).NotEmpty().When(x => x.AcceptanceId == null);
        RuleFor(x => x.ResultSummary).ProjectText(2000); RuleFor(x => x.OpenIssues).ProjectText(2000);
        RuleFor(x => x.ReportedCumulativeAmount).ProjectAmount();
        RuleFor(x => x.BasisAddendumIds).NotNull().Must(x => x == null || x.Distinct().Count() == x.Count);
        RuleFor(x => x.Phases).NotNull().Must(x => x == null || x.All(p => p != null) && x.Select(p => p.PhaseId).Distinct().Count() == x.Count);
        RuleForEach(x => x.Phases).NotNull().ChildRules(p =>
        {
            p.RuleFor(x => x.PhaseId).InclusiveBetween(1UL, (ulong)long.MaxValue);
            p.RuleFor(x => x.AcceptedContent).ProjectText(4000);
            p.RuleFor(x => x.RemainingIssues).ProjectText(2000);
            p.RuleFor(x => x.ValueKind).IsInEnum(); p.RuleFor(x => x.AcceptedValue).ProjectAmount();
            p.RuleFor(x => x.AcceptedValue).NotNull().When(x => x.ValueKind == Domain.Enums.ProjectAcceptanceValueKind.MONETARY);
            p.RuleFor(x => x.AcceptedValue).Null().When(x => x.ValueKind == Domain.Enums.ProjectAcceptanceValueKind.TECHNICAL_ONLY);
            p.RuleFor(x => x.SowVersionIds).NotNull().Must(x => x == null || x.Distinct().Count() == x.Count);
        });
    }
}

public class ProjectDocumentActionValidator : AbstractValidator<ProjectDocumentActionRequest>
{
    public ProjectDocumentActionValidator()
    {
        Include(new ProjectDossierMutationValidator());
        RuleFor(x => x.DocumentId).LessThanOrEqualTo((ulong)long.MaxValue);
        RuleFor(x => x.Operation).IsInEnum(); RuleFor(x => x.ConfirmationMethod).IsInEnum();
        RuleFor(x => x.Reason).ProjectText(2000); RuleFor(x => x.MissingSignedCopyReason).ProjectText(2000);
        RuleFor(x => x.ConfirmationDescription).ProjectText(2000);
        RuleFor(x => x.ReopenPhaseIds).NotNull().Must(x => x == null || x.Distinct().Count() == x.Count);
        RuleFor(x => x.Allocations).Must(x => x == null || x.All(i => i != null) && x.Select(i => i.PhaseId).Distinct().Count() == x.Count);
        RuleForEach(x => x.Allocations).NotNull().ChildRules(p => p.RuleFor(x => x.AllocatedValue).ProjectAmount());
    }
}

public class ProjectFinanceUpdateValidator : AbstractValidator<ProjectFinanceUpdateRequest>
{
    public ProjectFinanceUpdateValidator()
    {
        Include(new ProjectDossierMutationValidator());
        RuleFor(x => x.PhaseId).InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(x => x.BudgetCost).ProjectAmount(); RuleFor(x => x.ActualCostCumulative).ProjectAmount();
        RuleFor(x => x.EstimatedRemainingCost).ProjectAmount(); RuleFor(x => x.RecognizedRevenueCumulative).ProjectAmount();
        RuleFor(x => x.ReceivedAmountCumulative).ProjectAmount(); RuleFor(x => x.PaidCostCumulative).ProjectAmount();
        RuleFor(x => x.ExpectedPaymentAmount).ProjectAmount(); RuleFor(x => x.Notes).ProjectText(2000);
        RuleFor(x => x.ExpectedPaymentCondition).ProjectText(2000);
    }
}

public class ProjectAllocationsValidator : AbstractValidator<ProjectAllocationsRequest>
{
    public ProjectAllocationsValidator()
    {
        Include(new ProjectDossierMutationValidator());
        RuleFor(x => x.Items).NotNull().Must(x => x == null || x.All(i => i != null) && x.Select(i => i.PhaseId).Distinct().Count() == x.Count);
        RuleForEach(x => x.Items).NotNull().ChildRules(p =>
        { p.RuleFor(x => x.PhaseId).InclusiveBetween(1UL, (ulong)long.MaxValue); p.RuleFor(x => x.AllocatedValue).ProjectAmount(); });
        RuleFor(x => x.Reason).ProjectText(2000);
    }
}

public class ProjectPhaseAcceptanceValidator : AbstractValidator<ProjectPhaseAcceptanceRequest>
{
    public ProjectPhaseAcceptanceValidator()
    {
        Include(new ProjectDossierMutationValidator());
        RuleFor(x => x.PhaseId).InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(x => x.AcceptanceId).InclusiveBetween(1UL, (ulong)long.MaxValue).When(x => !x.Reopen);
        RuleFor(x => x.Reason).ProjectText(2000);
    }
}

public class ProjectDocumentFileValidator : AbstractValidator<ProjectDocumentFileRequest>
{
    public ProjectDocumentFileValidator()
    {
        Include(new ProjectDossierMutationValidator());
        RuleFor(x => x.FileId).InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(x => x.Kind).IsInEnum(); RuleFor(x => x.FileRole).IsInEnum(); RuleFor(x => x.Caption).ProjectText(500);
    }
}

public class ProjectContractActionValidator : AbstractValidator<ProjectContractActionRequest>
{
    public ProjectContractActionValidator()
    {
        Include(new ProjectDossierMutationValidator());
        RuleFor(x => x.ContractNumber).ProjectText(100); RuleFor(x => x.Name).ProjectText(200);
        RuleFor(x => x.PaymentTerms).ProjectText(2000); RuleFor(x => x.Reason).ProjectText(2000);
        RuleFor(x => x.ContractValue).ProjectAmount(); RuleFor(x => x.TaxAmount).ProjectAmount();
        RuleFor(x => x.Status).IsInEnum(); RuleFor(x => x.MissingSignedCopyReason).ProjectText(2000);
        RuleFor(x => x.OurSignerName).ProjectText(200); RuleFor(x => x.OurSignerTitle).ProjectText(200);
        RuleFor(x => x.CustomerSignerName).ProjectText(200); RuleFor(x => x.CustomerSignerTitle).ProjectText(200);
    }
}
