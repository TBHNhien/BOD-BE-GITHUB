using Application.Handlers.Aop.DTOs;
using MediatR;

namespace Application.Handlers.Aop.Queries.DownloadAopDocumentFile;

public sealed record DownloadAopDocumentFileQuery(int Year, ulong FileId) : IRequest<AopDocumentDownloadResult?>;
