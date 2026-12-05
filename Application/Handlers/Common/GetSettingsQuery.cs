using Application.Common.Models;
using Application.Interfaces.Repositories.System;
using Domain.Entities.System;
using Mapster;
using MediatR;

namespace Application.Handlers.Common;

public class GetSettingsRequest : IRequest<AppResponse<GetSettingsResponse>>;

public class GetSettingsResponse
{
    public ulong Id { get; set; }
    public required string WebsiteName { get; set; }
    public required string WebsiteSlogan { get; set; }
    public required string WebsiteOwner { get; set; }
    public string? Email { get; set; }
    public string? PhoneNumber { get; set; }
    public string? Address { get; set; }
    public string? Location { get; set; }
    public string? Discord { get; set; }
    public string? Facebook { get; set; }
    public string? Youtube { get; set; }
    public string? Instagram { get; set; }
    public string? MetaKeywords { get; set; }
    public string? MetaDescription { get; set; }
    public string? HeaderTags { get; set; }
    public string? FooterTags { get; set; }
}

public class GetSettingsQuery(
    ISettingRepository settingRepository
) : IRequestHandler<GetSettingsRequest, AppResponse<GetSettingsResponse>>
{
    public async Task<AppResponse<GetSettingsResponse>> Handle(
        GetSettingsRequest request, CancellationToken cancellationToken
    )
    {
        var setting = await settingRepository.FirstOrDefaultAsync(
            includes:
            [
                $"{nameof(Setting.Logo)}"
            ],
            asNoTracking: true,
            cancellationToken: cancellationToken
        );

        if (setting == null) return AppResponse<GetSettingsResponse>.Fail();

        var responseData = setting.Adapt<GetSettingsResponse>();

        return AppResponse<GetSettingsResponse>.Success(responseData);
    }
}