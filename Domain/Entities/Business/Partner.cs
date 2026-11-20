using System.ComponentModel.DataAnnotations;
using Domain.Entities.Base;

namespace Domain.Entities.Business;

public class Partner : DeletionAuditedEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string PartnerType { get; set; } = string.Empty;
    public string? ContactName { get; set; }
    [EmailAddress] public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Address { get; set; }
    public string? Notes { get; set; }
    public string Status { get; set; } = string.Empty;

    public IList<ProjectPartner> ProjectPartners { get; set; } = [];
    public IList<ProductPartner> ProductPartners { get; set; } = [];
}
