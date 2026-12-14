using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using MediatR;

namespace Application.Handlers.Projects.Queries.GetProjectSaasSubscriptions;

public record GetProjectSaasSubscriptionsQuery(ulong Id, bool Available)
    : IRequest<AppResponse<List<ProjectSaasSubscriptionResponse>>>;
