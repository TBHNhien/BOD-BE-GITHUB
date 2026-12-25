using System.ComponentModel.DataAnnotations;
using Domain.Entities.Base;

namespace Domain.Entities.Business;

public class PartnerContact : DeletionAuditedEntity
{
    public ulong PartnerId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Title { get; set; }
    public string? Phone { get; set; }
    [EmailAddress] public string? Email { get; set; }
    public string? Notes { get; set; }

    public Partner Partner { get; set; } = null!;
    public IList<ProjectContact> ProjectContacts { get; set; } = [];
}
