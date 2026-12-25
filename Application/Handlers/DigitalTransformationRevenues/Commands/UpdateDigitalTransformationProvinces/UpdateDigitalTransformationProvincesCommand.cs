using Application.Common.Models;
using Application.Handlers.DigitalTransformationRevenues.DTOs;
using MediatR;

namespace Application.Handlers.DigitalTransformationRevenues.Commands.UpdateDigitalTransformationProvinces;

public class UpdateDigitalTransformationProvincesCommand
    : IRequest<AppResponse<List<DigitalTransformationProvinceConfigItemDto>>>
{
    public List<ulong> ProvinceIds { get; set; } = [];
}
