using Domain.Entities.Business;
using Mapster;

namespace Application.Handlers.Industries.DTOs;

public class IndustryResponse
{
    public ulong Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; }
    public ulong? CreatorId { get; set; }
    public DateTime? CreatedAt { get; set; }
    public ulong? LastModifierId { get; set; }
    public DateTime? UpdatedAt { get; set; }

    private class Mapping : IRegister
    {
        public void Register(TypeAdapterConfig config) =>
            config.NewConfig<Industry, IndustryResponse>()
                .Map(dest => dest.UpdatedAt, src => src.LastModifiedAt);
    }
}
