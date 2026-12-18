namespace Domain.Entities.Business;

public class PartnerIndustry
{
    public ulong PartnerId { get; set; }
    public ulong IndustryId { get; set; }

    public Partner Partner { get; set; } = null!;
    public Industry Industry { get; set; } = null!;
}
