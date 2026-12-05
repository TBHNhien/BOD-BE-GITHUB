using Application.Handlers.Projects.DTOs;
using FluentValidation;
namespace Application.Handlers.Projects.Services;

public partial class ProjectDossierService
{
    public async Task ApplyProgressAsync(Domain.Entities.Business.Project p, ProjectProgressInput r, CancellationToken ct)
    {
        await new ProjectProgressInputValidator().ValidateAndThrowAsync(r, ct);
        CheckReportDate(r.ReportDate);
        p.ProgressHistories.Add(new()
        {
            ProjectId = p.Id,
            ReportDate = r.ReportDate!.Value,
            RecordedAt = Now,
            ProgressPercent = r.ProgressPercent,
            PlannedProgressPercent = r.PlannedProgressPercent,
            ScheduleStatus = r.ScheduleStatus,
            Summary = r.Summary ?? "",
            Blockers = r.Blockers,
            UpdatedByUserId = await ActorAsync(ct)
        });
        await dossier.SaveAsync(ct);
        var latest = p.ProgressHistories.Where(x => x.ReportDate <= Today).OrderByDescending(x => x.ReportDate)
            .ThenByDescending(x => x.RecordedAt).ThenByDescending(x => x.Id).First();
        p.ProgressPercent = latest.ProgressPercent; p.ScheduleStatus = latest.ScheduleStatus;
    }
}
