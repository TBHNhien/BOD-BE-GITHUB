namespace Domain.Entities.Business;

public class CrmLeadIndustry
{
    public ulong CrmLeadId { get; set; }
    public ulong IndustryId { get; set; }

    public CrmLead CrmLead { get; set; } = null!;
    public Industry Industry { get; set; } = null!;
}
