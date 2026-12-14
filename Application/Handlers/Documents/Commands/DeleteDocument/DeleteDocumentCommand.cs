using Application.Common.Models;
using MediatR;

namespace Application.Handlers.Documents.Commands.DeleteDocument;

public record DeleteDocumentCommand(ulong Id) : IRequest<AppResponse>;
