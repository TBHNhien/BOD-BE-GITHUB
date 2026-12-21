using Application.Common.Models;
using MediatR;

namespace Application.Handlers.Documents.Commands.CancelSharePointSync;

public record CancelSharePointSyncCommand : IRequest<AppResponse>;
