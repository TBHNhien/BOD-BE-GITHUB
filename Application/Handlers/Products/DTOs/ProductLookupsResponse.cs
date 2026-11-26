using Application.Handlers.Industries.DTOs;

namespace Application.Handlers.Products.DTOs;

public record ProductOwnerOption(ulong Id, string FullName);

public record ProductPartnerOption(ulong Id, string Code, string Name, string PartnerType, string Status);

public record ProductLookupsResponse(
    List<ProductOwnerOption> Owners,
    List<IndustryLookupResponse> Industries,
    List<ProductPartnerOption> Partners);
