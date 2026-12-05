using System.ComponentModel.DataAnnotations;
using Application.Common.Attributes;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.FileAttachments.Commands;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.System;
using Mapster;
using MediatR;

namespace Application.Handlers.Common;

public class UpdateSettingsRequest : IRequest<AppResponse>
{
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

    [MaxLength(1)]
    [MaxEachBase64FileSize(AppConstants.MaxFileSizeInKiloBytes)]
    [AllowBase64FileExtensions(AppConstants.AllowImageExtensions)]
    public List<Base64FileDefinition>? Files { get; set; }
}

public class UpdateSettingsCommand(
    IMediator mediator,
    IUnitOfWork uow,
    ISettingRepository settingRepository
) : IRequestHandler<UpdateSettingsRequest, AppResponse>
{
    public async Task<AppResponse> Handle(UpdateSettingsRequest request, CancellationToken cancellationToken)
    {
        var setting = await settingRepository.FirstOrDefaultAsync(cancellationToken: cancellationToken);
        if (setting == null) return AppResponse.Fail();

        request.Adapt(setting);

        await uow.ExecuteInTransactionAsync(
            async ct =>
            {
                if (request.Files is { Count: 1 })
                {
                    var createdAssets = await mediator.Send(new UploadBase64FilesCommand
                    {
                        Files = request.Files
                    }, ct);

                    if (createdAssets.Count > 0)
                        setting.Logo = createdAssets[0];
                }

                await settingRepository.SaveChangesAsync(ct);
            },
            cancellationToken: cancellationToken
        );

        return AppResponse.Success();
    }
}