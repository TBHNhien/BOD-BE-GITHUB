using Application.Common.Models;
using Application.Handlers.Documents.DTOs;
using MediatR;

namespace Application.Handlers.Documents.Commands.ToggleSharePointSync;

public record ToggleSharePointSyncCommand(bool Enabled) : IRequest<AppResponse<SharePointConfigResponse>>;
