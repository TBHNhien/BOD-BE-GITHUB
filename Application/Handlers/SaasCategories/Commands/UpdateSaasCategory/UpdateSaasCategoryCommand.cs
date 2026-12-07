using System.Text.Json.Serialization;
using Application.Common.Models;
using Application.Handlers.SaasCategories.DTOs;
using MediatR;

namespace Application.Handlers.SaasCategories.Commands.UpdateSaasCategory;

public class UpdateSaasCategoryCommand : SaasCategoryWriteRequest, IRequest<AppResponse<SaasCategoryResponse>>
{
    [JsonIgnore]
    public ulong Id { get; set; }
}
