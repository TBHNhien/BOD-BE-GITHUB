using Application.Common.Models;
using Application.Handlers.AuditLogs.DTOs;
using MediatR;

namespace Application.Handlers.AuditLogs.Queries.GetAuditLogFilters;

public class GetAuditLogFiltersQuery : IRequest<AppResponse<AuditLogFilterOptionsResponse>>;
