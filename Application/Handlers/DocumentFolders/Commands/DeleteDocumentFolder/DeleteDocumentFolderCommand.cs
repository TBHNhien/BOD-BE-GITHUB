using Application.Common.Models;
using MediatR;

namespace Application.Handlers.DocumentFolders.Commands.DeleteDocumentFolder;

public record DeleteDocumentFolderCommand(ulong Id) : IRequest<AppResponse>;
