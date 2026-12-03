using Application.Handlers.Projects.DTOs;
using Domain.Entities.Business;

namespace Application.Handlers.Projects.Services;

public partial class ProjectDossierService
{
    private static void Patch(ProjectAddendumWriteRequest r, ProjectContractAddendum e)
    {
        if (r.Specifies(nameof(r.Number))) e.Number = Text(r.Number);
        if (r.Specifies(nameof(r.Name))) e.Name = Text(r.Name) ?? "";
        if (r.Specifies(nameof(r.Summary))) e.Summary = Text(r.Summary);
        if (r.Specifies(nameof(r.OwnerUserId))) e.OwnerUserId = r.OwnerUserId;
        if (r.Specifies(nameof(r.OurSignerName))) e.OurSignerName = Text(r.OurSignerName);
        if (r.Specifies(nameof(r.OurSignerTitle))) e.OurSignerTitle = Text(r.OurSignerTitle);
        if (r.Specifies(nameof(r.CustomerSignerName))) e.CustomerSignerName = Text(r.CustomerSignerName);
        if (r.Specifies(nameof(r.CustomerSignerTitle))) e.CustomerSignerTitle = Text(r.CustomerSignerTitle);
        if (r.Specifies(nameof(r.AffectsScope))) e.AffectsScope = r.AffectsScope;
        if (r.Specifies(nameof(r.AffectsValue))) e.AffectsValue = r.AffectsValue;
        if (r.Specifies(nameof(r.AffectsTax))) e.AffectsTax = r.AffectsTax;
        if (r.Specifies(nameof(r.AffectsSchedule))) e.AffectsSchedule = r.AffectsSchedule;
        if (r.Specifies(nameof(r.AffectsPaymentTerms))) e.AffectsPaymentTerms = r.AffectsPaymentTerms;
        if (r.Specifies(nameof(r.AffectsOther))) e.AffectsOther = r.AffectsOther;
        if (r.Specifies(nameof(r.ChangeSummary))) e.ChangeSummary = Text(r.ChangeSummary) ?? "";
        if (r.Specifies(nameof(r.ValueDelta))) e.ValueDelta = r.ValueDelta;
        if (r.Specifies(nameof(r.TaxDelta))) e.TaxDelta = r.TaxDelta;
        if (r.Specifies(nameof(r.EffectiveDate))) e.EffectiveDate = r.EffectiveDate;
        if (r.Specifies(nameof(r.NewExpiryDate))) e.NewExpiryDate = r.NewExpiryDate;
        if (r.Specifies(nameof(r.NewPaymentTerms))) e.NewPaymentTerms = Text(r.NewPaymentTerms);
        if (r.Specifies(nameof(r.AffectedScope))) e.AffectedScope = r.AffectedScope;
        e.NormalizedNumber = Number(e.Number);
    }

    private static void Patch(ProjectSowWriteRequest r, ProjectSowVersion e)
    {
        if (r.Specifies(nameof(r.Name))) e.Name = Text(r.Name) ?? "";
        if (r.Specifies(nameof(r.Summary))) e.Summary = Text(r.Summary);
        if (r.Specifies(nameof(r.OwnerUserId))) e.OwnerUserId = r.OwnerUserId;
        if (r.Specifies(nameof(r.OurSignerName))) e.OurSignerName = Text(r.OurSignerName);
        if (r.Specifies(nameof(r.OurSignerTitle))) e.OurSignerTitle = Text(r.OurSignerTitle);
        if (r.Specifies(nameof(r.CustomerSignerName))) e.CustomerSignerName = Text(r.CustomerSignerName);
        if (r.Specifies(nameof(r.CustomerSignerTitle))) e.CustomerSignerTitle = Text(r.CustomerSignerTitle);
        if (r.Specifies(nameof(r.ScopeText))) e.ScopeText = Text(r.ScopeText) ?? "";
        if (r.Specifies(nameof(r.OutOfScopeText))) e.OutOfScopeText = Text(r.OutOfScopeText);
        if (r.Specifies(nameof(r.DeliverablesText))) e.DeliverablesText = Text(r.DeliverablesText) ?? "";
        if (r.Specifies(nameof(r.AcceptanceCriteriaText))) e.AcceptanceCriteriaText = Text(r.AcceptanceCriteriaText) ?? "";
        if (r.Specifies(nameof(r.CustomerResponsibilitiesText))) e.CustomerResponsibilitiesText = Text(r.CustomerResponsibilitiesText);
        if (r.Specifies(nameof(r.PlannedStartDate))) e.PlannedStartDate = r.PlannedStartDate;
        if (r.Specifies(nameof(r.PlannedEndDate))) e.PlannedEndDate = r.PlannedEndDate;
        if (r.Specifies(nameof(r.BasisAddendumId))) e.BasisAddendumId = r.BasisAddendumId;
    }

    private static void Patch(ProjectAcceptanceWriteRequest r, ProjectAcceptance e)
    {
        if (r.Specifies(nameof(r.Number))) e.Number = Text(r.Number);
        if (r.Specifies(nameof(r.Name))) e.Name = Text(r.Name) ?? "";
        if (r.Specifies(nameof(r.Summary))) e.Summary = Text(r.Summary);
        if (r.Specifies(nameof(r.OwnerUserId))) e.OwnerUserId = r.OwnerUserId;
        if (r.Specifies(nameof(r.OurSignerName))) e.OurSignerName = Text(r.OurSignerName);
        if (r.Specifies(nameof(r.OurSignerTitle))) e.OurSignerTitle = Text(r.OurSignerTitle);
        if (r.Specifies(nameof(r.CustomerSignerName))) e.CustomerSignerName = Text(r.CustomerSignerName);
        if (r.Specifies(nameof(r.CustomerSignerTitle))) e.CustomerSignerTitle = Text(r.CustomerSignerTitle);
        if (r.Specifies(nameof(r.AcceptanceDate))) e.AcceptanceDate = r.AcceptanceDate;
        if (r.Specifies(nameof(r.ResultSummary))) e.ResultSummary = Text(r.ResultSummary) ?? "";
        if (r.Specifies(nameof(r.OpenIssues))) e.OpenIssues = Text(r.OpenIssues);
        if (r.Specifies(nameof(r.ReportedCumulativeAmount))) e.ReportedCumulativeAmount = r.ReportedCumulativeAmount;
        e.NormalizedNumber = Number(e.Number);
    }
}
