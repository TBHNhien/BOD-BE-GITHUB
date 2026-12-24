using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Services;
using Domain.Entities.Business;
using Domain.Enums;
namespace Application.Handlers.Projects.Services;

public class ProjectFinanceRollup(IProjectRepository projects, IProjectDossierRepository dossier,
    ICurrentUserService currentUser, IDateTimeService clock, ICurrentOperationService operation,
    ProjectSuggestedCostService suggestedCosts)
{
    public async Task RefreshAsync(Project project, CancellationToken ct)
    {
        await projects.SaveChangesAsync(ct);
        var loaded = await dossier.LoadAsync(project.Id, false, ct);
        if (loaded == null || (!loaded.Phases.Any(p => p.Finances.Count > 0 || (p.Status == ProjectPhaseStatus.ACCEPTED && p.AllocatedValue.HasValue)) && loaded.CostBreakdowns.Count == 0)) return;
        var date = DateOnly.FromDateTime(clock.SeaNow);
        var suggestedCost = await suggestedCosts.GetForProjectAsync(loaded, date, ct);
        var snapshot = ProjectFinancials.Project(loaded, date, suggestedCost);
        snapshot.RecordedAt = ToDatabaseTime(clock.UtcNow); snapshot.CreatedByUserId = currentUser.UserId!.Value;
        snapshot.ProjectRevision = project.Revision + 1; snapshot.ChangeSetId = operation.ChangeSetId;
        snapshot.UpdateOrigin = ProjectFinanceUpdateOrigin.MANUAL;
        project.Finances.Add(snapshot);
    }
    internal static DateTime ToDatabaseTime(DateTime utc) => utc.AddTicks(-(utc.Ticks % TimeSpan.TicksPerMicrosecond));
}
