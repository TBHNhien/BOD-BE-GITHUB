using Domain.Entities.Base;
using Domain.Entities.System;

namespace Domain.Entities.Business;

public class DigitalTransformationRevenue : DeletionAuditedEntity
{
    public ulong ProvinceId { get; set; }
    public DateOnly PeriodStart { get; set; }
    public decimal Revenue { get; set; }
    public string? Notes { get; set; }

    public VietnamProvince Province { get; set; } = null!;
}
