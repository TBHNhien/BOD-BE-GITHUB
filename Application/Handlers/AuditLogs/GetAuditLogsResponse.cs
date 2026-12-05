using Domain.Entities.System;
using Mapster;

namespace Application.Handlers.AuditLogs;

public class GetAuditLogsResponse
{
    public string Action { get; set; } = string.Empty;
    public string EntityTable { get; set; } = string.Empty;
    public string EntityName { get; set; } = string.Empty;
    public string EntityId { get; set; } = string.Empty;
    public string? FieldName { get; set; }
    public string? OldValue { get; set; }
    public string? NewValue { get; set; }
    public Guid ChangeSetId { get; set; }
    public DateTime? CreatedAt { get; set; }
    public ulong? CreatorId { get; set; }
    public string? ModifiedBy { get; set; }

    private class Mapping : IRegister
    {
        public void Register(TypeAdapterConfig config)
        {
            config.NewConfig<AuditLog, GetAuditLogsResponse>()
                .Map(dest => dest.ModifiedBy,
                    src => src.Creator != null
                        ? src.Creator.FullName : null)
                ;
        }
    }

}

public class AuditLogPaginationResponse
{
    public string Action { get; set; } = string.Empty;
    public string EntityTable { get; set; } = string.Empty;
    public string EntityName { get; set; } = string.Empty;
    public string EntityId { get; set; } = string.Empty;
    public Guid ChangeSetId { get; set; }
    public DateTime? CreatedAt { get; set; }
    public ulong? CreatorId { get; set; }
    public string? ModifiedBy { get; set; }
    public List<ModifiedFieldInfo> ModifiedFields { get; set; } = new();
}

public class ModifiedFieldInfo
{
    public string? FieldName { get; set; }
    public string? OldValue { get; set; }
    public string? NewValue { get; set; }
}