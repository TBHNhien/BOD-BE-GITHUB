using Application.Common.Models;
using Application.Handlers.SaasCategories.DTOs;
using MediatR;

namespace Application.Handlers.SaasCategories.Commands.CreateSaasCategory;

public class CreateSaasCategoryCommand : SaasCategoryWriteRequest, IRequest<AppResponse<SaasCategoryResponse>>;
