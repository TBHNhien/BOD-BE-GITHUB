using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Documents.DTOs;
using Application.Interfaces.Paginate;
using MediatR;

namespace Application.Handlers.Documents.Queries.GetDocumentSyncLogs;

public record GetDocumentSyncLogsQuery(int Page = 1, int PageSize = AppConstants.DefaultPageSize)
    : IRequest<AppResponse<IPaginate<DocumentSyncLogResponse>>>;
