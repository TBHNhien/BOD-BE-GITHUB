using Domain.Entities.Base;

namespace Domain.Entities.System;

public class VietnamProvince : BaseEntity
{
    public string Code { get; set; } = null!;
    public string Name { get; set; } = null!;
    public string Type { get; set; } = null!;
    public string NameSearchNormalized { get; set; } = string.Empty;
    public bool IsDigitalTransformationFeatured { get; set; }
    public ICollection<VietnamWard> Wards { get; set; } = new List<VietnamWard>();
}
