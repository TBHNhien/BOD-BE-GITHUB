using Application.Common.Models;
using Application.Handlers.Documents.DTOs;
using Application.Interfaces.Paginate;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.Documents.Queries.GetDocumentSyncLogs;

public class GetDocumentSyncLogsQueryHandler(IDocumentSyncLogRepository syncLogRepository)
    : IRequestHandler<GetDocumentSyncLogsQuery, AppResponse<IPaginate<DocumentSyncLogResponse>>>
{
    public async Task<AppResponse<IPaginate<DocumentSyncLogResponse>>> Handle(
        GetDocumentSyncLogsQuery request,
        CancellationToken cancellationToken)
    {
        var page = Math.Max(1, request.Page);
        var size = Math.Clamp(request.PageSize, 1, 100);
        var paged = await syncLogRepository.GetPagedLogsAsync(page, size, cancellationToken);

        var mapped = new MappedPaginate<DocumentSyncLogResponse>
        {
            Page = paged.Page,
            Size = paged.Size,
            Total = paged.Total,
            TotalPages = paged.TotalPages,
            Items = paged.Items.Select(DocumentSyncLogResponse.FromEntity).ToList()
        };

        return AppResponse<IPaginate<DocumentSyncLogResponse>>.Success(mapped);
    }

    private sealed class MappedPaginate<T> : IPaginate<T>
    {
        public int Size { get; set; }
        public int Page { get; set; }
        public int Total { get; set; }
        public int TotalPages { get; set; }
        public IList<T> Items { get; set; } = [];
    }
}
