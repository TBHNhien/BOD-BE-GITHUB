using Application.Common.Models;
using MediatR;

namespace Application.Handlers.Aop.Commands.DeleteAopDocument;

public sealed record DeleteAopDocumentCommand(int Year, ulong DocumentId) : IRequest<AppResponse>;
