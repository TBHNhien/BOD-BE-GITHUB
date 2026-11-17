using System.Text.Json;
using Application.Interfaces.Repositories.System;
using Domain.Entities.System;
using MediatR;

namespace Application.Handlers.Seeders.Commands.SeedAddressData;

public class SeedAddressDataCommandHandler(
    IVietnamProvinceRepository provinceRepository,
    IVietnamWardRepository wardRepository
) : IRequestHandler<SeedAddressDataCommand>
{
    public async Task Handle(SeedAddressDataCommand request, CancellationToken cancellationToken)
    {
        var provinceJson = await File.ReadAllTextAsync("SeedData/provinces.json", cancellationToken);
        var wardJson = await File.ReadAllTextAsync("SeedData/wards.json", cancellationToken);

        var provinceDict = JsonSerializer.Deserialize<Dictionary<string, ProvinceSeed>>(provinceJson)
                           ?? new();

        var wardDict = JsonSerializer.Deserialize<Dictionary<string, WardSeed>>(wardJson)
                       ?? new();
        
        var existingProvinceCodes = (await provinceRepository
                .GetAllAsync<string>(selector: p => p.Code, cancellationToken: cancellationToken))
            .ToHashSet();

        var existingWardCodes = (await wardRepository
                .GetAllAsync<string>(selector: w => w.Code, cancellationToken: cancellationToken))
            .ToHashSet();

        var provinces = provinceDict.Values
            .Where(p => !string.IsNullOrWhiteSpace(p.Code) 
                        && !string.IsNullOrWhiteSpace(p.Name) 
                        && !existingProvinceCodes.Contains(p.Code))
            .Select(p => new VietnamProvince
            {
                Code = p.Code,
                Name = p.Name,
                Type = p.Type
            }).ToList();

        provinceRepository.AddRange(provinces);
        await provinceRepository.SaveChangesAsync(cancellationToken);

        var wards = wardDict.Values
            .Where(w => !string.IsNullOrWhiteSpace(w.Code) 
                        && !string.IsNullOrWhiteSpace(w.ProvinceCode)
                        && !string.IsNullOrWhiteSpace(w.Name)
                        && !existingWardCodes.Contains(w.Code))
            .Select(w => new VietnamWard
            {
                Code = w.Code,
                Name = w.Name,
                Type = w.Type,
                ProvinceCode = w.ProvinceCode
            }).ToList();

        wardRepository.AddRange(wards);
        await wardRepository.SaveChangesAsync(cancellationToken);
    }
}