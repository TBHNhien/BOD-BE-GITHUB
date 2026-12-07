using Application.Handlers.Projects.DTOs;
using Application.Common.Localization;
using Domain.Entities.Business;
namespace Application.Handlers.Projects.Services;

public static class ProjectPhaseContractValues
{
    public static ProjectPhaseContractValueCheckResponse Check(Project p, long? revision = null, ulong? phaseId = null,
        decimal? candidate = null, bool replace = false)
    {
        var values = p.Phases.Where(ph => !ph.IsGeneralFinance && (!replace || ph.Id != phaseId)).Select(ph => ph.AllocatedValue).ToList();
        if (replace && (phaseId == null || p.Phases.Any(ph => ph.Id == phaseId && !ph.IsGeneralFinance))) values.Add(candidate);
        var total = ProjectFinancials.SumComplete(values);
        var known = values.Where(x => x.HasValue).Sum(x => x!.Value);
        var missing = values.Count(x => !x.HasValue);
        var contract = p.Contract == null ? null : ProjectContractTerms.Resolve(p.Contract, DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7))).ContractValue;
        bool? exceeded = !contract.HasValue ? null : known > contract ? true : missing > 0 || values.Count == 0 ? null : false;
        var warnings = new List<ProjectPhaseValueWarning>();
        if (!contract.HasValue) warnings.Add(new("CONTRACT_VALUE_UNKNOWN", L.Get("ProjectPhase_ContractValueUnknown")));
        if (missing > 0) warnings.Add(new("PHASE_CONTRACT_VALUE_INCOMPLETE", L.Get("ProjectPhase_ValueIncomplete")));
        if (exceeded == true) warnings.Add(new("PHASE_CONTRACT_VALUE_EXCEEDED", L.Get("ProjectPhase_ValueExceeded")));
        return new(p.Id, revision ?? p.Revision, p.Currency, contract, total, known, missing, exceeded,
            contract.HasValue ? Math.Max(known - contract.Value, 0) : null, warnings);
    }
}
