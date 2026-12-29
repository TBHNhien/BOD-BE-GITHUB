using System.Net;
using Application.Common.Helpers;
using Application.Common.Localization;
using Application.Common.Models;
using Application.Handlers.OrgUnits.DTOs;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using MediatR;

namespace Application.Handlers.OrgUnits.Commands.CreateOrgUnit;

public class CreateOrgUnitCommandHandler(IOrgUnitRepository orgUnitRepository, IUnitOfWork unitOfWork)
    : IRequestHandler<CreateOrgUnitCommand, AppResponse<OrgUnitCreatedResponse>>
{
    public Task<AppResponse<OrgUnitCreatedResponse>> Handle(
        CreateOrgUnitCommand request,
        CancellationToken cancellationToken)
    {
        var hasCustomCode = !string.IsNullOrWhiteSpace(request.Code);

        if (hasCustomCode)
        {
            return unitOfWork.ExecuteInTransactionAsync(
                ct => CreateUnitAsync(request, request.Code!.Trim().ToUpperInvariant(), isCustomCode: true, ct),
                cancellationToken: cancellationToken);
        }

        return unitOfWork.ExecuteWithCodeRetryAsync<OrgUnit, AppResponse<OrgUnitCreatedResponse>>(
            ct => CreateUnitAsync(request, customCode: null, isCustomCode: false, ct),
            cancellationToken: cancellationToken);
    }

    private async Task<AppResponse<OrgUnitCreatedResponse>> CreateUnitAsync(
        CreateOrgUnitCommand request,
        string? customCode,
        bool isCustomCode,
        CancellationToken ct)
    {
        if (request.ParentId.HasValue)
        {
            var parentExists = await orgUnitRepository.AnyAsync(x => x.Id == request.ParentId.Value, ct);
            if (!parentExists)
            {
                return AppResponse<OrgUnitCreatedResponse>.Fail(
                    L.Get("OrgUnit_ParentNotFound"),
                    statusCode: HttpStatusCode.BadRequest);
            }
        }

        string? code;
        if (isCustomCode)
        {
            code = customCode;
            if (await orgUnitRepository.CodeExistsAsync(code!, ct))
            {
                return AppResponse<OrgUnitCreatedResponse>.Fail(
                    L.Get("OrgUnit_CodeAlreadyExists", code!),
                    statusCode: HttpStatusCode.Conflict);
            }
        }
        else
        {
            code = await EntityCodeGenerator.GenerateAsync(request.Name, "ORG", orgUnitRepository.CodeExistsAsync, ct);
            if (code == null)
            {
                return AppResponse<OrgUnitCreatedResponse>.Fail(
                    L.Get("OrgUnit_CannotGenerateCode"),
                    statusCode: HttpStatusCode.Conflict);
            }
        }

        var entity = new OrgUnit
        {
            Code = code!,
            Name = request.Name.Trim(),
            NameEn = string.IsNullOrWhiteSpace(request.NameEn) ? null : request.NameEn.Trim(),
            ParentId = request.ParentId,
            Headcount = request.Headcount,
            DisplayOrder = request.DisplayOrder,
            IsActive = request.IsActive
        };

        orgUnitRepository.Add(entity);
        await orgUnitRepository.SaveChangesAsync(ct);

        return AppResponse<OrgUnitCreatedResponse>.Success(
            new OrgUnitCreatedResponse { Id = entity.Id, Code = entity.Code },
            L.Get("OrgUnit_CreatedSuccess"));
    }
}
