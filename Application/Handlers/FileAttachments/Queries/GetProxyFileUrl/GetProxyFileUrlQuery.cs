using Domain.Enums;
using MediatR;

namespace Application.Handlers.FileAttachments.Queries.GetProxyFileUrl;

public class GetProxyFileUrlQuery : IRequest<string?>
{
    public string FilePath { get; set; } = string.Empty;
}
