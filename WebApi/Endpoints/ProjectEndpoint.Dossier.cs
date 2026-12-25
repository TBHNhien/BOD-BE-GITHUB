using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Partners.DTOs;
using Application.Handlers.Partners.Queries.GetPartnerContacts;
using Application.Interfaces.Services;
using Application.Handlers.Projects.Commands.SaveProjectDocument;
using Application.Handlers.Projects.Commands.DeleteProjectDocument;
using Application.Handlers.Projects.Commands.SaveProjectFinancialDetails;
using Application.Handlers.Projects.Commands.UpdateProjectFinance;
using Application.Handlers.Projects.Commands.UpdateProjectMilestones;
using Application.Handlers.Projects.Commands.UpdateProjectResources;
using Application.Handlers.Projects.Commands.UploadProjectDocuments;
using Application.Handlers.Projects.DTOs;
using Application.Handlers.Projects.Queries.GetProjectDocuments;
using Application.Handlers.Projects.Queries.GetProjectPhaseMilestones;
using Application.Handlers.Projects.Queries.GetProjectFinancialDetails;
using Application.Handlers.Projects.Queries.GetProjectDossierOverview;
using Application.Handlers.Projects.Queries.GetProjectContractTerms;
using Application.Handlers.Projects.Queries.GetProjectResources;
using Application.Handlers.Projects.Queries.DownloadProjectDocument;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using WebApi.Extensions;
namespace WebApi.Endpoints;

public partial class ProjectEndpoint
{
    private static void MapProjectDossierRoutes(RouteGroupBuilder group)
    {
        group.MapGet("/customers/{customerId}/contacts", async (ulong customerId, IMediator m, CancellationToken ct) =>
            (await m.Send(new GetPartnerContactsQuery { PartnerId = customerId, CustomerOnly = true }, ct)).ToResult())
            .RequireAuthorization(Permissions.Project.Read)
            .WithName("Project.GetCustomerContacts")
            .WithSummary("Get contact list of a customer for project contact multiselect")
            .Produces<AppResponse<List<PartnerContactResponse>>>();
        group.MapGet("/{id}/overview", async (ulong id, IMediator m, CancellationToken ct, DateOnly? asOfDate = null, int? year = null) =>
            (await m.Send(new GetProjectDossierOverviewQuery { ProjectId = id, AsOfDate = asOfDate, Year = year }, ct)).ToResult())
            .RequireAuthorization(Permissions.Project.Read).WithName("Project.GetOverview");
        group.MapGet("/{id}/resources", async (ulong id, IMediator m, CancellationToken ct) =>
            (await m.Send(new GetProjectResourcesQuery(id), ct)).ToResult())
            .RequireAuthorization(Permissions.Project.Read).WithName("Project.GetResources")
            .WithSummary("Get project resource staffing assignments and calculated personnel cost");
        group.MapPut("/{id}/resources", async (ulong id, [FromBody] UpdateProjectResourcesCommand request, IMediator m, CancellationToken ct) =>
        {
            request.ProjectId = id;
            return (await m.Send(request, ct)).ToResult();
        }).RequireAuthorization(Permissions.Project.Update).WithName("Project.UpdateResources")
            .WithSummary("Replace project resource role assignments and auto-sync personnel cost")
            .WithDescription("Assign staffing quantities by resourceRoleId (with optional unitCostOverride). Defaults to each role's configured DefaultUnitCost and recalculates ProjectCostBreakdown.Personnel.");

        group.MapGet("/{id}/phases/{phaseId}/milestones", async (ulong id, ulong phaseId, IMediator mediator, CancellationToken ct) =>
            (await mediator.Send(new GetProjectPhaseMilestonesQuery(id, phaseId), ct)).ToResult())
            .RequireAuthorization(Permissions.Project.Read).WithName("Project.GetPhaseMilestones")
            .WithSummary("Get the milestone timeline for a project phase")
            .Produces<AppResponse<ProjectMilestonesResponse>>();
        group.MapPut("/{id}/phases/{phaseId}/milestones", async (ulong id, ulong phaseId, [FromBody] UpdateProjectMilestonesCommand request, IMediator mediator, CancellationToken ct) =>
        {
            request.ProjectId = id;
            request.PhaseId = phaseId;
            return (await mediator.Send(request, ct)).ToResult();
        }).RequireAuthorization(Permissions.Project.Update).WithName("Project.UpdatePhaseMilestones")
            .WithSummary("Update the milestone timeline for a project phase")
            .Produces<AppResponse<ProjectMilestonesResponse>>();
        group.MapGet("/{id}/contract/terms", async (ulong id, IMediator m, CancellationToken ct, DateOnly? asOfDate = null) =>
            (await m.Send(new GetProjectContractTermsQuery { ProjectId = id, AsOfDate = asOfDate }, ct)).ToResult())
            .RequireAuthorization(Permissions.Project.Read).WithName("Project.GetContractTerms");
        group.MapPost("/{id}/phases/{phaseId}/finance-updates", async (ulong id, ulong phaseId, [FromBody] UpdateProjectFinanceCommand r, IMediator m, CancellationToken ct) =>
        { r.ProjectId = id; r.PhaseId = phaseId; return (await m.Send(r, ct)).ToResult(); })
            .RequireAuthorization(Permissions.Project.FinanceUpdate).WithName("Project.UpdatePhaseFinance");
        group.MapPost("/{id}/financial-details", async (ulong id, [FromBody] SaveProjectFinancialDetailsCommand r, IMediator m, CancellationToken ct) =>
        { r.ProjectId = id; return (await m.Send(r, ct)).ToResult(); })
            .RequireAuthorization(Permissions.Project.FinanceUpdate).WithName("Project.SaveFinancialDetails");
        group.MapGet("/{id}/financial-details", async (ulong id, IMediator m, CancellationToken ct, DateOnly? asOfDate = null) =>
            (await m.Send(new GetProjectFinancialDetailsQuery { ProjectId = id, AsOfDate = asOfDate }, ct)).ToResult())
            .RequireAuthorization(Permissions.Project.Read).WithName("Project.GetFinancialDetails");
        group.MapGet("/{id}/documents", async (ulong id, IMediator m, CancellationToken ct) =>
            (await m.Send(new GetProjectDocumentsQuery { ProjectId = id }, ct)).ToResult())
            .RequireAuthorization(Permissions.Project.Read).WithName("Project.GetDocuments");
        group.MapGet("/{id}/documents/{documentId}", async (ulong id, ulong documentId, IMediator m, CancellationToken ct) =>
            (await m.Send(new GetProjectDocumentsQuery { ProjectId = id, DocumentId = documentId }, ct)).ToResult())
            .RequireAuthorization(Permissions.Project.Read).WithName("Project.GetDocument");
        group.MapPost("/{id}/documents", async (ulong id, [FromBody] SaveProjectDocumentCommand r, IMediator m, CancellationToken ct) =>
        { r.ProjectId = id; return (await m.Send(r, ct)).ToResult(); })
            .RequireAuthorization(Permissions.Project.Update).WithName("Project.CreateDocument")
            .WithDescription("Create a document from a private file uploaded to this project. No expectedProjectRevision is required.");
        group.MapPatch("/{id}/documents/{documentId}", async (ulong id, ulong documentId, [FromBody] SaveProjectDocumentCommand r, IMediator m, CancellationToken ct) =>
        { r.ProjectId = id; r.DocumentId = documentId; return (await m.Send(r, ct)).ToResult(); })
            .RequireAuthorization(Permissions.Project.Update).WithName("Project.UpdateDocument")
            .WithDescription("Update document metadata or replace its file with a private file uploaded to the same project. No expectedProjectRevision is required.");
        group.MapDelete("/{id}/documents/{documentId}", async (ulong id, ulong documentId, long expectedProjectRevision, IMediator m, CancellationToken ct) =>
            (await m.Send(new DeleteProjectDocumentCommand { ProjectId = id, DocumentId = documentId, ExpectedProjectRevision = expectedProjectRevision }, ct)).ToResult())
            .RequireAuthorization(Permissions.Project.Update).WithName("Project.DeleteDocument");
        group.MapPost("/{id}/document-files", async (ulong id, [FromForm] UploadProjectDocumentsCommand r, IMediator m, CancellationToken ct) =>
        { r.ProjectId = id; return (await m.Send(r, ct)).ToResult(); })
            .RequireAuthorization(Permissions.Project.Update).WithName("Project.UploadDocuments")
            .WithDescription("Stage private files without checking or incrementing the project revision. OperationId makes retries idempotent; attach files separately to create or update a document.")
            .DisableAntiforgery();
        group.MapGet("/{id}/document-files/{fileId}/download", async (ulong id, ulong fileId, IMediator m, CancellationToken ct) =>
        {
            var file = await m.Send(new DownloadProjectDocumentQuery { ProjectId = id, FileId = fileId }, ct);
            return Results.File(file.Stream!, file.ContentType ?? "application/octet-stream", file.FileName);
        }).RequireAuthorization(Permissions.Project.Read).WithName("Project.DownloadDocument");

        group.MapPost("/{id}/logo", async (ulong id, IFormFile file, IEntityLogoService logoService, CancellationToken ct) =>
            (await logoService.UploadProjectLogoAsync(id, file, ct)).ToResult())
            .RequireAuthorization(Permissions.Project.Update)
            .DisableAntiforgery()
            .WithName("Project.UploadLogo")
            .WithSummary("Upload or replace a project logo image (PNG/JPG/WEBP/GIF, max 5MB)")
            .Produces<AppResponse<EntityLogoUploadResult>>(StatusCodes.Status200OK);

        group.MapDelete("/{id}/logo", async (ulong id, IEntityLogoService logoService, CancellationToken ct) =>
            (await logoService.DeleteProjectLogoAsync(id, ct)).ToResult())
            .RequireAuthorization(Permissions.Project.Update)
            .WithName("Project.DeleteLogo")
            .WithSummary("Remove the logo of a project");

        group.MapGet("/{id}/logo", async (ulong id, IEntityLogoService logoService, HttpContext httpContext, CancellationToken ct) =>
        {
            var file = await logoService.GetProjectLogoStreamAsync(id, ct);
            if (file == null) return Results.NotFound();
            httpContext.Response.Headers.CacheControl = "private, max-age=3600";
            return Results.File(file.Stream, file.ContentType, enableRangeProcessing: true);
        }).RequireAuthorization()
            .WithName("Project.GetLogo")
            .WithSummary("Stream the logo image of a project");
    }
}
