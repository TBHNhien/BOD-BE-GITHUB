using Application.Common.Models;
using Application.Handlers.Documents.DTOs;
using MediatR;

namespace Application.Handlers.Documents.Commands.SyncSharePointDocuments;

public record SyncSharePointDocumentsCommand(string TriggerSource = "MANUAL")
    : IRequest<AppResponse<DocumentSyncResultDto>>;
