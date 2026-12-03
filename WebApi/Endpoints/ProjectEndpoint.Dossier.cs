using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using WebApi.Extensions;
using Application.Handlers.Projects.Commands.SaveProjectAddendum;
using Application.Handlers.Projects.Commands.TransitionProjectAddendum;
using Application.Handlers.Projects.Commands.SaveProjectSow;
using Application.Handlers.Projects.Commands.TransitionProjectSow;
using Application.Handlers.Projects.Commands.SaveProjectAcceptance;
using Application.Handlers.Projects.Commands.TransitionProjectAcceptance;
using Application.Handlers.Projects.Commands.UpdateProjectFinance;
using Application.Handlers.Projects.Commands.UpdateProjectAllocations;
using Application.Handlers.Projects.Commands.AcceptProjectPhase;
using Application.Handlers.Projects.Commands.ManageProjectDocumentFile;
using Application.Handlers.Projects.Commands.ConfirmProjectContract;
using Application.Handlers.Projects.Commands.UploadProjectDocuments;
using Application.Handlers.Projects.Queries.GetProjectDossierOverview;
using Application.Handlers.Projects.Queries.GetProjectAddenda;
using Application.Handlers.Projects.Queries.GetProjectAddendum;
using Application.Handlers.Projects.Queries.GetProjectSows;
using Application.Handlers.Projects.Queries.GetProjectSow;
using Application.Handlers.Projects.Queries.GetProjectSowVersion;
using Application.Handlers.Projects.Queries.GetProjectAcceptances;
using Application.Handlers.Projects.Queries.GetProjectAcceptance;
using Application.Handlers.Projects.Queries.GetProjectPhaseDossier;
using Application.Handlers.Projects.Queries.GetProjectContractTerms;
using Application.Handlers.Projects.Queries.GetProjectAllocations;
using Application.Handlers.Projects.Queries.PreviewProjectAddendum;
using Application.Handlers.Projects.Queries.PreviewProjectAcceptance;
using Application.Handlers.Projects.Queries.DownloadProjectDocument;

namespace WebApi.Endpoints;

public partial class ProjectEndpoint
{
    private static void MapProjectDossierRoutes(RouteGroupBuilder group)
    {
        group.MapGet("/{id}/overview", async (ulong id, IMediator mediator, CancellationToken ct) =>
        {
            var r = new GetProjectDossierOverviewQuery { ProjectId = id };

            return (await mediator.Send(r, ct)).ToResult();
        }).RequireAuthorization(Permissions.Project.Read).WithName("Project.GetOverview")
            .Produces<AppResponse<object>>();
        group.MapGet("/{id}/contract/terms", async (ulong id, IMediator mediator, CancellationToken ct, [FromQuery] DateOnly? asOfDate = null) =>
        {
            var r = new GetProjectContractTermsQuery { ProjectId = id, AsOfDate = asOfDate };

            return (await mediator.Send(r, ct)).ToResult();
        }).RequireAuthorization(Permissions.Project.Read).WithName("Project.GetContractTerms")
            .Produces<AppResponse<object>>();
        group.MapGet("/{id}/contract/addenda", async (ulong id, IMediator mediator, CancellationToken ct, [FromQuery] string? q = null, [FromQuery] string? status = null, [FromQuery(Name = "phaseId")] ulong? filterPhaseId = null, [FromQuery] DateOnly? fromDate = null, [FromQuery] DateOnly? toDate = null, [FromQuery] bool? missingSignedCopy = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 10) =>
        {
            var r = new GetProjectAddendaQuery { ProjectId = id, Q = q, Status = status, PhaseId = filterPhaseId, FromDate = fromDate, ToDate = toDate, MissingSignedCopy = missingSignedCopy, Page = page, PageSize = pageSize };

            return (await mediator.Send(r, ct)).ToResult();
        }).RequireAuthorization(Permissions.Project.Read).WithName("Project.GetContractAddenda")
            .Produces<AppResponse<PaginationResponse<ProjectAddendumResponse>>>();
        group.MapGet("/{id}/contract/addenda/{addendumId}", async (ulong id, ulong addendumId, IMediator mediator, CancellationToken ct) =>
        {
            var r = new GetProjectAddendumQuery { ProjectId = id };
            r.DocumentId = addendumId;
            return (await mediator.Send(r, ct)).ToResult();
        }).RequireAuthorization(Permissions.Project.Read).WithName("Project.GetContractAddendaByAddendumId")
            .Produces<AppResponse<ProjectAddendumResponse>>();
        group.MapGet("/{id}/sows", async (ulong id, IMediator mediator, CancellationToken ct, [FromQuery] string? q = null, [FromQuery] string? status = null, [FromQuery(Name = "phaseId")] ulong? filterPhaseId = null, [FromQuery] DateOnly? fromDate = null, [FromQuery] DateOnly? toDate = null, [FromQuery] bool? missingSignedCopy = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 10) =>
        {
            var r = new GetProjectSowsQuery { ProjectId = id, Q = q, Status = status, PhaseId = filterPhaseId, FromDate = fromDate, ToDate = toDate, MissingSignedCopy = missingSignedCopy, Page = page, PageSize = pageSize };

            return (await mediator.Send(r, ct)).ToResult();
        }).RequireAuthorization(Permissions.Project.Read).WithName("Project.GetSows")
            .Produces<AppResponse<PaginationResponse<ProjectSowResponse>>>();
        group.MapGet("/{id}/sows/{sowId}", async (ulong id, ulong sowId, IMediator mediator, CancellationToken ct) =>
        {
            var r = new GetProjectSowQuery { ProjectId = id };
            r.DocumentId = sowId;
            return (await mediator.Send(r, ct)).ToResult();
        }).RequireAuthorization(Permissions.Project.Read).WithName("Project.GetSowsBySowId")
            .Produces<AppResponse<ProjectSowResponse>>();
        group.MapGet("/{id}/sows/{sowId}/versions/{versionId}", async (ulong id, ulong sowId, ulong versionId, IMediator mediator, CancellationToken ct) =>
        {
            var r = new GetProjectSowVersionQuery { ProjectId = id };
            r.DocumentId = sowId;
            r.VersionId = versionId;
            return (await mediator.Send(r, ct)).ToResult();
        }).RequireAuthorization(Permissions.Project.Read).WithName("Project.GetSowsBySowIdVersionsByVersionId")
            .Produces<AppResponse<ProjectSowVersionResponse>>();
        group.MapGet("/{id}/acceptances", async (ulong id, IMediator mediator, CancellationToken ct, [FromQuery] string? q = null, [FromQuery] string? status = null, [FromQuery(Name = "phaseId")] ulong? filterPhaseId = null, [FromQuery] DateOnly? fromDate = null, [FromQuery] DateOnly? toDate = null, [FromQuery] bool? missingSignedCopy = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 10) =>
        {
            var r = new GetProjectAcceptancesQuery { ProjectId = id, Q = q, Status = status, PhaseId = filterPhaseId, FromDate = fromDate, ToDate = toDate, MissingSignedCopy = missingSignedCopy, Page = page, PageSize = pageSize };

            return (await mediator.Send(r, ct)).ToResult();
        }).RequireAuthorization(Permissions.Project.Read).WithName("Project.GetAcceptances")
            .Produces<AppResponse<PaginationResponse<ProjectAcceptanceResponse>>>();
        group.MapGet("/{id}/acceptances/{acceptanceId}", async (ulong id, ulong acceptanceId, IMediator mediator, CancellationToken ct) =>
        {
            var r = new GetProjectAcceptanceQuery { ProjectId = id };
            r.DocumentId = acceptanceId;
            return (await mediator.Send(r, ct)).ToResult();
        }).RequireAuthorization(Permissions.Project.Read).WithName("Project.GetAcceptancesByAcceptanceId")
            .Produces<AppResponse<ProjectAcceptanceResponse>>();
        group.MapGet("/{id}/phases/{phaseId}/dossier", async (ulong id, ulong phaseId, IMediator mediator, CancellationToken ct) =>
        {
            var r = new GetProjectPhaseDossierQuery { ProjectId = id };
            r.DocumentId = phaseId;
            return (await mediator.Send(r, ct)).ToResult();
        }).RequireAuthorization(Permissions.Project.Read).WithName("Project.GetPhasesByPhaseIdDossier")
            .Produces<AppResponse<object>>();
        group.MapGet("/{id}/phase-allocations", async (ulong id, IMediator mediator, CancellationToken ct) =>
        {
            var r = new GetProjectAllocationsQuery { ProjectId = id };

            return (await mediator.Send(r, ct)).ToResult();
        }).RequireAuthorization(Permissions.Project.Read).WithName("Project.GetPhaseAllocations")
            .Produces<AppResponse<object>>();
        group.MapPost("/{id}/contract/sign", async (ulong id, [FromBody] ConfirmProjectContractCommand r, IMediator mediator, CancellationToken ct) =>
        {
            r.ProjectId = id;
            return (await mediator.Send(r, ct)).ToResult();
        }).RequireAuthorization(Permissions.Project.DocumentConfirm).WithName("Project.PostContractSign")
            .Produces<AppResponse<ProjectDossierMutationResponse>>();
        group.MapPost("/{id}/contract/corrections", async (ulong id, [FromBody] ConfirmProjectContractCommand r, IMediator mediator, CancellationToken ct) =>
        {
            r.ProjectId = id;
            r.Correct = true;
            return (await mediator.Send(r, ct)).ToResult();
        }).RequireAuthorization(Permissions.Project.DocumentCorrect).WithName("Project.PostContractCorrections")
            .Produces<AppResponse<ProjectDossierMutationResponse>>();
        group.MapPost("/{id}/contract/status", async (ulong id, [FromBody] ConfirmProjectContractCommand r, IMediator mediator, CancellationToken ct) =>
        {
            r.ProjectId = id;
            return (await mediator.Send(r, ct)).ToResult();
        }).RequireAuthorization(Permissions.Project.DocumentConfirm).WithName("Project.PostContractStatus")
            .Produces<AppResponse<ProjectDossierMutationResponse>>();
        group.MapPost("/{id}/contract/addenda", async (ulong id, [FromBody] SaveProjectAddendumCommand r, IMediator mediator, CancellationToken ct) =>
        {
            r.ProjectId = id;
            return (await mediator.Send(r, ct)).ToResult();
        }).RequireAuthorization(Permissions.Project.Update).WithName("Project.PostContractAddenda")
            .Produces<AppResponse<ProjectDossierMutationResponse>>();
        group.MapPatch("/{id}/contract/addenda/{addendumId}", async (ulong id, ulong addendumId, [FromBody] SaveProjectAddendumCommand r, IMediator mediator, CancellationToken ct) =>
        {
            r.ProjectId = id;
            r.AddendumId = addendumId;
            return (await mediator.Send(r, ct)).ToResult();
        }).RequireAuthorization(Permissions.Project.Update).WithName("Project.PatchContractAddendaByAddendumId")
            .Produces<AppResponse<ProjectDossierMutationResponse>>();
        group.MapPost("/{id}/sows", async (ulong id, [FromBody] SaveProjectSowCommand r, IMediator mediator, CancellationToken ct) =>
        {
            r.ProjectId = id;
            return (await mediator.Send(r, ct)).ToResult();
        }).RequireAuthorization(Permissions.Project.Update).WithName("Project.PostSows")
            .Produces<AppResponse<ProjectDossierMutationResponse>>();
        group.MapPost("/{id}/sows/{sowId}/versions", async (ulong id, ulong sowId, [FromBody] SaveProjectSowCommand r, IMediator mediator, CancellationToken ct) =>
        {
            r.ProjectId = id;
            r.SowId = sowId;
            return (await mediator.Send(r, ct)).ToResult();
        }).RequireAuthorization(Permissions.Project.Update).WithName("Project.PostSowsBySowIdVersions")
            .Produces<AppResponse<ProjectDossierMutationResponse>>();
        group.MapPatch("/{id}/sows/{sowId}/versions/{versionId}", async (ulong id, ulong sowId, ulong versionId, [FromBody] SaveProjectSowCommand r, IMediator mediator, CancellationToken ct) =>
        {
            r.ProjectId = id;
            r.SowId = sowId;
            r.VersionId = versionId;
            return (await mediator.Send(r, ct)).ToResult();
        }).RequireAuthorization(Permissions.Project.Update).WithName("Project.PatchSowsBySowIdVersionsByVersionId")
            .Produces<AppResponse<ProjectDossierMutationResponse>>();
        group.MapPost("/{id}/acceptances", async (ulong id, [FromBody] SaveProjectAcceptanceCommand r, IMediator mediator, CancellationToken ct) =>
        {
            r.ProjectId = id;
            return (await mediator.Send(r, ct)).ToResult();
        }).RequireAuthorization(Permissions.Project.Update).WithName("Project.PostAcceptances")
            .Produces<AppResponse<ProjectDossierMutationResponse>>();
        group.MapPatch("/{id}/acceptances/{acceptanceId}", async (ulong id, ulong acceptanceId, [FromBody] SaveProjectAcceptanceCommand r, IMediator mediator, CancellationToken ct) =>
        {
            r.ProjectId = id;
            r.AcceptanceId = acceptanceId;
            return (await mediator.Send(r, ct)).ToResult();
        }).RequireAuthorization(Permissions.Project.Update).WithName("Project.PatchAcceptancesByAcceptanceId")
            .Produces<AppResponse<ProjectDossierMutationResponse>>();
        group.MapPost("/{id}/phases/{phaseId}/finance-updates", async (ulong id, ulong phaseId, [FromBody] UpdateProjectFinanceCommand r, IMediator mediator, CancellationToken ct) =>
        {
            r.ProjectId = id;
            r.PhaseId = phaseId;
            return (await mediator.Send(r, ct)).ToResult();
        }).RequireAuthorization(Permissions.Project.FinanceUpdate).WithName("Project.PostPhasesByPhaseIdFinanceUpdates")
            .Produces<AppResponse<ProjectDossierMutationResponse>>();
        group.MapPut("/{id}/phase-allocations", async (ulong id, [FromBody] UpdateProjectAllocationsCommand r, IMediator mediator, CancellationToken ct) =>
        {
            r.ProjectId = id;
            return (await mediator.Send(r, ct)).ToResult();
        }).RequireAuthorization(Permissions.Project.Update).WithName("Project.PutPhaseAllocations")
            .Produces<AppResponse<ProjectDossierMutationResponse>>();
        group.MapPost("/{id}/phases/{phaseId}/accept", async (ulong id, ulong phaseId, [FromBody] AcceptProjectPhaseCommand r, IMediator mediator, CancellationToken ct) =>
        {
            r.ProjectId = id;
            r.PhaseId = phaseId;
            return (await mediator.Send(r, ct)).ToResult();
        }).RequireAuthorization(Permissions.Project.DocumentConfirm).WithName("Project.PostPhasesByPhaseIdAccept")
            .Produces<AppResponse<ProjectDossierMutationResponse>>();
        group.MapPost("/{id}/phases/{phaseId}/reopen-acceptance", async (ulong id, ulong phaseId, [FromBody] AcceptProjectPhaseCommand r, IMediator mediator, CancellationToken ct) =>
        {
            r.ProjectId = id;
            r.PhaseId = phaseId;
            r.Reopen = true;
            return (await mediator.Send(r, ct)).ToResult();
        }).RequireAuthorization(Permissions.Project.DocumentCorrect).WithName("Project.PostPhasesByPhaseIdReopenAcceptance")
            .Produces<AppResponse<ProjectDossierMutationResponse>>();
        group.MapPost("/{id}/contract/addenda/{addendumId}/submit", async (ulong id, ulong addendumId, [FromBody] TransitionProjectAddendumCommand r, IMediator mediator, CancellationToken ct) =>
        {
            r.ProjectId = id;
            r.DocumentId = addendumId;
            r.Operation = ProjectDocumentOperation.SUBMIT;
            return (await mediator.Send(r, ct)).ToResult();
        }).RequireAuthorization(Permissions.Project.Update).WithName("Project.PostContractAddendaByAddendumIdSubmit")
            .Produces<AppResponse<ProjectDossierMutationResponse>>();
        group.MapPost("/{id}/contract/addenda/{addendumId}/return-to-draft", async (ulong id, ulong addendumId, [FromBody] TransitionProjectAddendumCommand r, IMediator mediator, CancellationToken ct) =>
        {
            r.ProjectId = id;
            r.DocumentId = addendumId;
            r.Operation = ProjectDocumentOperation.RETURN_TO_DRAFT;
            return (await mediator.Send(r, ct)).ToResult();
        }).RequireAuthorization(Permissions.Project.Update).WithName("Project.PostContractAddendaByAddendumIdReturnToDraft")
            .Produces<AppResponse<ProjectDossierMutationResponse>>();
        group.MapPost("/{id}/contract/addenda/{addendumId}/sign", async (ulong id, ulong addendumId, [FromBody] TransitionProjectAddendumCommand r, IMediator mediator, CancellationToken ct) =>
        {
            r.ProjectId = id;
            r.DocumentId = addendumId;
            r.Operation = ProjectDocumentOperation.SIGN;
            return (await mediator.Send(r, ct)).ToResult();
        }).RequireAuthorization(Permissions.Project.DocumentConfirm).WithName("Project.PostContractAddendaByAddendumIdSign")
            .Produces<AppResponse<ProjectDossierMutationResponse>>();
        group.MapPost("/{id}/contract/addenda/{addendumId}/cancel", async (ulong id, ulong addendumId, [FromBody] TransitionProjectAddendumCommand r, IMediator mediator, CancellationToken ct) =>
        {
            r.ProjectId = id;
            r.DocumentId = addendumId;
            r.Operation = ProjectDocumentOperation.CANCEL;
            return (await mediator.Send(r, ct)).ToResult();
        }).RequireAuthorization(Permissions.Project.Update).WithName("Project.PostContractAddendaByAddendumIdCancel")
            .Produces<AppResponse<ProjectDossierMutationResponse>>();
        group.MapPost("/{id}/contract/addenda/{addendumId}/replacement-drafts", async (ulong id, ulong addendumId, [FromBody] TransitionProjectAddendumCommand r, IMediator mediator, CancellationToken ct) =>
        {
            r.ProjectId = id;
            r.DocumentId = addendumId;
            r.Operation = ProjectDocumentOperation.REPLACEMENT_DRAFT;
            return (await mediator.Send(r, ct)).ToResult();
        }).RequireAuthorization(Permissions.Project.DocumentCorrect).WithName("Project.PostContractAddendaByAddendumIdReplacementDrafts")
            .Produces<AppResponse<ProjectDossierMutationResponse>>();
        group.MapPost("/{id}/contract/addenda/{addendumId}/void", async (ulong id, ulong addendumId, [FromBody] TransitionProjectAddendumCommand r, IMediator mediator, CancellationToken ct) =>
        {
            r.ProjectId = id;
            r.DocumentId = addendumId;
            r.Operation = ProjectDocumentOperation.VOID;
            return (await mediator.Send(r, ct)).ToResult();
        }).RequireAuthorization(Permissions.Project.DocumentCorrect).WithName("Project.PostContractAddendaByAddendumIdVoid")
            .Produces<AppResponse<ProjectDossierMutationResponse>>();
        group.MapDelete("/{id}/contract/addenda/{addendumId}", async (ulong id, ulong addendumId, [FromQuery] long expectedProjectRevision, IMediator mediator, CancellationToken ct) =>
        {
            return (await mediator.Send(new TransitionProjectAddendumCommand { ProjectId = id, ExpectedProjectRevision = expectedProjectRevision, DocumentId = addendumId, Operation = ProjectDocumentOperation.DELETE }, ct)).ToResult();
        }).RequireAuthorization(Permissions.Project.Update).WithName("Project.DeleteContractAddendaByAddendumId")
            .Produces<AppResponse<ProjectDossierMutationResponse>>();
        group.MapPost("/{id}/sows/{sowId}/versions/{versionId}/submit", async (ulong id, ulong sowId, ulong versionId, [FromBody] TransitionProjectSowCommand r, IMediator mediator, CancellationToken ct) =>
        {
            r.ProjectId = id;
            r.DocumentId = versionId;
            r.SowId = sowId;
            r.Operation = ProjectDocumentOperation.SUBMIT;
            return (await mediator.Send(r, ct)).ToResult();
        }).RequireAuthorization(Permissions.Project.Update).WithName("Project.PostSowsBySowIdVersionsByVersionIdSubmit")
            .Produces<AppResponse<ProjectDossierMutationResponse>>();
        group.MapPost("/{id}/sows/{sowId}/versions/{versionId}/return-to-draft", async (ulong id, ulong sowId, ulong versionId, [FromBody] TransitionProjectSowCommand r, IMediator mediator, CancellationToken ct) =>
        {
            r.ProjectId = id;
            r.DocumentId = versionId;
            r.SowId = sowId;
            r.Operation = ProjectDocumentOperation.RETURN_TO_DRAFT;
            return (await mediator.Send(r, ct)).ToResult();
        }).RequireAuthorization(Permissions.Project.Update).WithName("Project.PostSowsBySowIdVersionsByVersionIdReturnToDraft")
            .Produces<AppResponse<ProjectDossierMutationResponse>>();
        group.MapPost("/{id}/sows/{sowId}/versions/{versionId}/confirm", async (ulong id, ulong sowId, ulong versionId, [FromBody] TransitionProjectSowCommand r, IMediator mediator, CancellationToken ct) =>
        {
            r.ProjectId = id;
            r.DocumentId = versionId;
            r.SowId = sowId;
            r.Operation = ProjectDocumentOperation.CONFIRM;
            return (await mediator.Send(r, ct)).ToResult();
        }).RequireAuthorization(Permissions.Project.DocumentConfirm).WithName("Project.PostSowsBySowIdVersionsByVersionIdConfirm")
            .Produces<AppResponse<ProjectDossierMutationResponse>>();
        group.MapPost("/{id}/sows/{sowId}/versions/{versionId}/cancel", async (ulong id, ulong sowId, ulong versionId, [FromBody] TransitionProjectSowCommand r, IMediator mediator, CancellationToken ct) =>
        {
            r.ProjectId = id;
            r.DocumentId = versionId;
            r.SowId = sowId;
            r.Operation = ProjectDocumentOperation.CANCEL;
            return (await mediator.Send(r, ct)).ToResult();
        }).RequireAuthorization(Permissions.Project.Update).WithName("Project.PostSowsBySowIdVersionsByVersionIdCancel")
            .Produces<AppResponse<ProjectDossierMutationResponse>>();
        group.MapPost("/{id}/sows/{sowId}/versions/{versionId}/void", async (ulong id, ulong sowId, ulong versionId, [FromBody] TransitionProjectSowCommand r, IMediator mediator, CancellationToken ct) =>
        {
            r.ProjectId = id;
            r.DocumentId = versionId;
            r.SowId = sowId;
            r.Operation = ProjectDocumentOperation.VOID;
            return (await mediator.Send(r, ct)).ToResult();
        }).RequireAuthorization(Permissions.Project.DocumentCorrect).WithName("Project.PostSowsBySowIdVersionsByVersionIdVoid")
            .Produces<AppResponse<ProjectDossierMutationResponse>>();
        group.MapDelete("/{id}/sows/{sowId}/versions/{versionId}", async (ulong id, ulong sowId, ulong versionId, [FromQuery] long expectedProjectRevision, IMediator mediator, CancellationToken ct) =>
        {
            return (await mediator.Send(new TransitionProjectSowCommand { ProjectId = id, ExpectedProjectRevision = expectedProjectRevision, DocumentId = versionId, Operation = ProjectDocumentOperation.DELETE, SowId = sowId }, ct)).ToResult();
        }).RequireAuthorization(Permissions.Project.Update).WithName("Project.DeleteSowsBySowIdVersionsByVersionId")
            .Produces<AppResponse<ProjectDossierMutationResponse>>();
        group.MapPost("/{id}/acceptances/{acceptanceId}/submit", async (ulong id, ulong acceptanceId, [FromBody] TransitionProjectAcceptanceCommand r, IMediator mediator, CancellationToken ct) =>
        {
            r.ProjectId = id;
            r.DocumentId = acceptanceId;
            r.Operation = ProjectDocumentOperation.SUBMIT;
            return (await mediator.Send(r, ct)).ToResult();
        }).RequireAuthorization(Permissions.Project.Update).WithName("Project.PostAcceptancesByAcceptanceIdSubmit")
            .Produces<AppResponse<ProjectDossierMutationResponse>>();
        group.MapPost("/{id}/acceptances/{acceptanceId}/return-to-draft", async (ulong id, ulong acceptanceId, [FromBody] TransitionProjectAcceptanceCommand r, IMediator mediator, CancellationToken ct) =>
        {
            r.ProjectId = id;
            r.DocumentId = acceptanceId;
            r.Operation = ProjectDocumentOperation.RETURN_TO_DRAFT;
            return (await mediator.Send(r, ct)).ToResult();
        }).RequireAuthorization(Permissions.Project.Update).WithName("Project.PostAcceptancesByAcceptanceIdReturnToDraft")
            .Produces<AppResponse<ProjectDossierMutationResponse>>();
        group.MapPost("/{id}/acceptances/{acceptanceId}/sign", async (ulong id, ulong acceptanceId, [FromBody] TransitionProjectAcceptanceCommand r, IMediator mediator, CancellationToken ct) =>
        {
            r.ProjectId = id;
            r.DocumentId = acceptanceId;
            r.Operation = ProjectDocumentOperation.SIGN;
            return (await mediator.Send(r, ct)).ToResult();
        }).RequireAuthorization(Permissions.Project.DocumentConfirm).WithName("Project.PostAcceptancesByAcceptanceIdSign")
            .Produces<AppResponse<ProjectDossierMutationResponse>>();
        group.MapPost("/{id}/acceptances/{acceptanceId}/cancel", async (ulong id, ulong acceptanceId, [FromBody] TransitionProjectAcceptanceCommand r, IMediator mediator, CancellationToken ct) =>
        {
            r.ProjectId = id;
            r.DocumentId = acceptanceId;
            r.Operation = ProjectDocumentOperation.CANCEL;
            return (await mediator.Send(r, ct)).ToResult();
        }).RequireAuthorization(Permissions.Project.Update).WithName("Project.PostAcceptancesByAcceptanceIdCancel")
            .Produces<AppResponse<ProjectDossierMutationResponse>>();
        group.MapPost("/{id}/acceptances/{acceptanceId}/replacement-drafts", async (ulong id, ulong acceptanceId, [FromBody] TransitionProjectAcceptanceCommand r, IMediator mediator, CancellationToken ct) =>
        {
            r.ProjectId = id;
            r.DocumentId = acceptanceId;
            r.Operation = ProjectDocumentOperation.REPLACEMENT_DRAFT;
            return (await mediator.Send(r, ct)).ToResult();
        }).RequireAuthorization(Permissions.Project.DocumentCorrect).WithName("Project.PostAcceptancesByAcceptanceIdReplacementDrafts")
            .Produces<AppResponse<ProjectDossierMutationResponse>>();
        group.MapPost("/{id}/acceptances/{acceptanceId}/void", async (ulong id, ulong acceptanceId, [FromBody] TransitionProjectAcceptanceCommand r, IMediator mediator, CancellationToken ct) =>
        {
            r.ProjectId = id;
            r.DocumentId = acceptanceId;
            r.Operation = ProjectDocumentOperation.VOID;
            return (await mediator.Send(r, ct)).ToResult();
        }).RequireAuthorization(Permissions.Project.DocumentCorrect).WithName("Project.PostAcceptancesByAcceptanceIdVoid")
            .Produces<AppResponse<ProjectDossierMutationResponse>>();
        group.MapDelete("/{id}/acceptances/{acceptanceId}", async (ulong id, ulong acceptanceId, [FromQuery] long expectedProjectRevision, IMediator mediator, CancellationToken ct) =>
        {
            return (await mediator.Send(new TransitionProjectAcceptanceCommand { ProjectId = id, ExpectedProjectRevision = expectedProjectRevision, DocumentId = acceptanceId, Operation = ProjectDocumentOperation.DELETE }, ct)).ToResult();
        }).RequireAuthorization(Permissions.Project.Update).WithName("Project.DeleteAcceptancesByAcceptanceId")
            .Produces<AppResponse<ProjectDossierMutationResponse>>();
        group.MapDelete("/{id}/sows/{sowId}", async (ulong id, ulong sowId, [FromQuery] long expectedProjectRevision, IMediator mediator, CancellationToken ct) =>
        {
            return (await mediator.Send(new TransitionProjectSowCommand { ProjectId = id, SowId = sowId, ExpectedProjectRevision = expectedProjectRevision, Operation = ProjectDocumentOperation.DELETE }, ct)).ToResult();
        }).RequireAuthorization(Permissions.Project.Update).WithName("Project.DeleteSowsBySowId")
            .Produces<AppResponse<ProjectDossierMutationResponse>>();
        group.MapPost("/{id}/contract/addenda/{addendumId}/sign-preview", async (ulong id, ulong addendumId, [FromBody] PreviewProjectAddendumQuery r, IMediator mediator, CancellationToken ct) =>
        {
            r.ProjectId = id;
            r.DocumentId = addendumId;
            r.Operation = ProjectDocumentOperation.SIGN;
            return (await mediator.Send(r, ct)).ToResult();
        }).RequireAuthorization(Permissions.Project.DocumentConfirm).WithName("Project.PostContractAddendaByAddendumIdSignPreview")
            .Produces<AppResponse<ProjectDossierPreviewResponse>>();
        group.MapPost("/{id}/acceptances/{acceptanceId}/sign-preview", async (ulong id, ulong acceptanceId, [FromBody] PreviewProjectAcceptanceQuery r, IMediator mediator, CancellationToken ct) =>
        {
            r.ProjectId = id;
            r.DocumentId = acceptanceId;
            r.Operation = ProjectDocumentOperation.SIGN;
            return (await mediator.Send(r, ct)).ToResult();
        }).RequireAuthorization(Permissions.Project.DocumentConfirm).WithName("Project.PostAcceptancesByAcceptanceIdSignPreview")
            .Produces<AppResponse<ProjectDossierPreviewResponse>>();
        group.MapPost("/{id}/contract/files/{fileId}", async (ulong id, ulong fileId, [FromBody] ManageProjectDocumentFileCommand r, IMediator mediator, CancellationToken ct) =>
        {
            r.ProjectId = id;
            r.DocumentId = id;
            r.Kind = ProjectDocumentKind.CONTRACT;
            r.FileId = fileId;
            return (await mediator.Send(r, ct)).ToResult();
        }).RequireAuthorization(Permissions.Project.Update).WithName("Project.PostContractFilesByFileId")
            .Produces<AppResponse<ProjectDossierMutationResponse>>();
        group.MapDelete("/{id}/contract/files/{fileId}", async (ulong id, ulong fileId, [FromQuery] long expectedProjectRevision, IMediator mediator, CancellationToken ct) =>
        {
            return (await mediator.Send(new ManageProjectDocumentFileCommand { ProjectId = id, FileId = fileId, ExpectedProjectRevision = expectedProjectRevision, Remove = true, Kind = ProjectDocumentKind.CONTRACT, DocumentId = id }, ct)).ToResult();
        }).RequireAuthorization(Permissions.Project.Update).WithName("Project.DeleteContractFilesByFileId")
            .Produces<AppResponse<ProjectDossierMutationResponse>>();
        group.MapPost("/{id}/contract/addenda/{addendumId}/files/{fileId}", async (ulong id, ulong addendumId, ulong fileId, [FromBody] ManageProjectDocumentFileCommand r, IMediator mediator, CancellationToken ct) =>
        {
            r.ProjectId = id;
            r.DocumentId = addendumId;
            r.Kind = ProjectDocumentKind.ADDENDUM;
            r.FileId = fileId;
            return (await mediator.Send(r, ct)).ToResult();
        }).RequireAuthorization(Permissions.Project.Update).WithName("Project.PostContractAddendaByAddendumIdFilesByFileId")
            .Produces<AppResponse<ProjectDossierMutationResponse>>();
        group.MapDelete("/{id}/contract/addenda/{addendumId}/files/{fileId}", async (ulong id, ulong addendumId, ulong fileId, [FromQuery] long expectedProjectRevision, IMediator mediator, CancellationToken ct) =>
        {
            return (await mediator.Send(new ManageProjectDocumentFileCommand { ProjectId = id, FileId = fileId, ExpectedProjectRevision = expectedProjectRevision, Remove = true, Kind = ProjectDocumentKind.ADDENDUM, DocumentId = addendumId }, ct)).ToResult();
        }).RequireAuthorization(Permissions.Project.Update).WithName("Project.DeleteContractAddendaByAddendumIdFilesByFileId")
            .Produces<AppResponse<ProjectDossierMutationResponse>>();
        group.MapPost("/{id}/sows/{sowId}/versions/{versionId}/files/{fileId}", async (ulong id, ulong sowId, ulong versionId, ulong fileId, [FromBody] ManageProjectDocumentFileCommand r, IMediator mediator, CancellationToken ct) =>
        {
            r.ProjectId = id;
            r.DocumentId = versionId;
            r.SowId = sowId;
            r.Kind = ProjectDocumentKind.SOW_VERSION;
            r.FileId = fileId;
            return (await mediator.Send(r, ct)).ToResult();
        }).RequireAuthorization(Permissions.Project.Update).WithName("Project.PostSowsBySowIdVersionsByVersionIdFilesByFileId")
            .Produces<AppResponse<ProjectDossierMutationResponse>>();
        group.MapDelete("/{id}/sows/{sowId}/versions/{versionId}/files/{fileId}", async (ulong id, ulong sowId, ulong versionId, ulong fileId, [FromQuery] long expectedProjectRevision, IMediator mediator, CancellationToken ct) =>
        {
            return (await mediator.Send(new ManageProjectDocumentFileCommand { ProjectId = id, FileId = fileId, ExpectedProjectRevision = expectedProjectRevision, Remove = true, Kind = ProjectDocumentKind.SOW_VERSION, DocumentId = versionId, SowId = sowId }, ct)).ToResult();
        }).RequireAuthorization(Permissions.Project.Update).WithName("Project.DeleteSowsBySowIdVersionsByVersionIdFilesByFileId")
            .Produces<AppResponse<ProjectDossierMutationResponse>>();
        group.MapPost("/{id}/acceptances/{acceptanceId}/files/{fileId}", async (ulong id, ulong acceptanceId, ulong fileId, [FromBody] ManageProjectDocumentFileCommand r, IMediator mediator, CancellationToken ct) =>
        {
            r.ProjectId = id;
            r.DocumentId = acceptanceId;
            r.Kind = ProjectDocumentKind.ACCEPTANCE;
            r.FileId = fileId;
            return (await mediator.Send(r, ct)).ToResult();
        }).RequireAuthorization(Permissions.Project.Update).WithName("Project.PostAcceptancesByAcceptanceIdFilesByFileId")
            .Produces<AppResponse<ProjectDossierMutationResponse>>();
        group.MapDelete("/{id}/acceptances/{acceptanceId}/files/{fileId}", async (ulong id, ulong acceptanceId, ulong fileId, [FromQuery] long expectedProjectRevision, IMediator mediator, CancellationToken ct) =>
        {
            return (await mediator.Send(new ManageProjectDocumentFileCommand { ProjectId = id, FileId = fileId, ExpectedProjectRevision = expectedProjectRevision, Remove = true, Kind = ProjectDocumentKind.ACCEPTANCE, DocumentId = acceptanceId }, ct)).ToResult();
        }).RequireAuthorization(Permissions.Project.Update).WithName("Project.DeleteAcceptancesByAcceptanceIdFilesByFileId")
            .Produces<AppResponse<ProjectDossierMutationResponse>>();
        group.MapPost("/{id}/document-files", async (ulong id, [FromForm] UploadProjectDocumentsCommand r, IMediator mediator, CancellationToken ct) =>
        {
            r.ProjectId = id;
            return (await mediator.Send(r, ct)).ToResult();
        }).RequireAuthorization(Permissions.Project.Update).WithName("Project.PostDocumentFiles")
            .Produces<AppResponse<ProjectDocumentUploadResponse>>().DisableAntiforgery();
        group.MapGet("/{id}/document-files/{fileId}/download", async (ulong id, ulong fileId, IMediator mediator, CancellationToken ct) =>
        {
            var file = await mediator.Send(new DownloadProjectDocumentQuery { ProjectId = id, FileId = fileId }, ct);
            return Results.File(file.Stream!, file.ContentType ?? "application/octet-stream", file.FileName);
        }).RequireAuthorization(Permissions.Project.Read).WithName("Project.DownloadDocument");
    }
}
