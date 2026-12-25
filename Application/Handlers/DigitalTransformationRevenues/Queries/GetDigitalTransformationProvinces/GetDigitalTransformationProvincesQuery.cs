using Application.Common.Models;
using Application.Handlers.DigitalTransformationRevenues.DTOs;
using MediatR;

namespace Application.Handlers.DigitalTransformationRevenues.Queries.GetDigitalTransformationProvinces;

public class GetDigitalTransformationProvincesQuery
    : IRequest<AppResponse<List<DigitalTransformationProvinceConfigItemDto>>>
{
    public bool? SelectedOnly { get; set; }
}
