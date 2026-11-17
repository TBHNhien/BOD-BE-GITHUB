using Domain.Entities.Base;

namespace Domain.Entities.System;

public class VietnamWard : BaseEntity
{
    public string Code { get; set; } = null!;
    public string Name { get; set; } = null!;
    public string Type { get; set; } = null!;
    public string NameSearchNormalized { get; set; } = string.Empty;
    public string ProvinceCode { get; set; } = null!;

    public VietnamProvince Province { get; set; } = null!;
}
