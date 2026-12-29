using System.Globalization;
using Application.Common.Localization;
using Domain.Enums;

namespace Application.Handlers.Aop.DTOs;

public static class AopConstants
{
    public const string DefaultCompanyCode = "mebisoft";
    public const string DefaultCurrency = "VND";
    public const int MinYear = 2020;
    public const int MaxYear = 2100;
    public const long MaxAmountVnd = 1_000_000_000_000L; // 1,000 tỷ VND
    public const int MaxNoteLength = 2000;
    public const long MaxFileSizeBytes = 20L * 1024 * 1024; // 20 MB
    public const int MaxFilesPerUploadBatch = 10;
    public const int MaxFilesPerPlan = 120;

    public static IReadOnlyList<(AopRevenueSource Source, string Code, string Name, int SortOrder)> RevenueSources =>
    [
        (AopRevenueSource.Project, "project", L.Get("Aop_RevenueSource_Project"), 1),
        (AopRevenueSource.Saas, "saas", L.Get("Aop_RevenueSource_Saas"), 2),
        (AopRevenueSource.DigitalTransformation, "digital_transformation", L.Get("Aop_RevenueSource_DigitalTransformation"), 3)
    ];

    public static string ToApiRevenueSource(AopRevenueSource source) => source switch
    {
        AopRevenueSource.Project => "project",
        AopRevenueSource.Saas => "saas",
        AopRevenueSource.DigitalTransformation => "digital_transformation",
        _ => "project"
    };

    public static string GetRevenueSourceName(AopRevenueSource source) => source switch
    {
        AopRevenueSource.Project => L.Get("Aop_RevenueSource_Project"),
        AopRevenueSource.Saas => L.Get("Aop_RevenueSource_Saas"),
        AopRevenueSource.DigitalTransformation => L.Get("Aop_RevenueSource_DigitalTransformation"),
        _ => source.ToString()
    };

    public static int GetRevenueSourceSortOrder(AopRevenueSource source) => source switch
    {
        AopRevenueSource.Project => 1,
        AopRevenueSource.Saas => 2,
        AopRevenueSource.DigitalTransformation => 3,
        _ => 99
    };

    public static bool TryParseRevenueSource(string? value, out AopRevenueSource source)
    {
        switch (value?.Trim().ToLowerInvariant())
        {
            case "project":
                source = AopRevenueSource.Project;
                return true;
            case "saas":
                source = AopRevenueSource.Saas;
                return true;
            case "digital_transformation":
                source = AopRevenueSource.DigitalTransformation;
                return true;
            default:
                source = default;
                return false;
        }
    }

    public static string ToApiGroup(AopDocumentGroup group) => group switch
    {
        AopDocumentGroup.Plan => "plan",
        AopDocumentGroup.Quotation => "quotation",
        AopDocumentGroup.Voucher => "voucher",
        AopDocumentGroup.Other => "other",
        _ => "other"
    };

    public static bool TryParseGroup(string? value, out AopDocumentGroup group)
    {
        switch (value?.Trim().ToLowerInvariant())
        {
            case "plan":
                group = AopDocumentGroup.Plan;
                return true;
            case "quotation":
                group = AopDocumentGroup.Quotation;
                return true;
            case "voucher":
                group = AopDocumentGroup.Voucher;
                return true;
            case "other":
                group = AopDocumentGroup.Other;
                return true;
            default:
                group = default;
                return false;
        }
    }

    public static bool TryParsePeriod(string? value, out AopReportPeriod period)
    {
        switch (value?.Trim().ToLowerInvariant())
        {
            case "year":
                period = AopReportPeriod.Year;
                return true;
            case "month":
                period = AopReportPeriod.Month;
                return true;
            default:
                period = default;
                return false;
        }
    }

    public static string BuildDownloadUrl(int year, ulong fileId) =>
        $"/api/v1/aop/plans/{year}/document-files/{fileId}/download";

    /// <summary>
    /// Parses a non-negative integer VND string (0..MaxAmountVnd).
    /// Returns true with null when input is null. Empty/whitespace/negative/decimal/overflow strings return false.
    /// </summary>
    public static bool TryParseNullableAmountVnd(string? value, out long? parsed)
    {
        if (value is null)
        {
            parsed = null;
            return true;
        }

        if (!TryParseRequiredAmountVnd(value, out var nonNull))
        {
            parsed = null;
            return false;
        }

        parsed = nonNull;
        return true;
    }

    /// <summary>
    /// Parses a required non-negative integer VND string (0..MaxAmountVnd).
    /// Rejects whitespace, signs, decimals, and values above MaxAmountVnd.
    /// </summary>
    public static bool TryParseRequiredAmountVnd(string? value, out long parsed)
    {
        parsed = 0;
        if (string.IsNullOrEmpty(value))
            return false;

        foreach (var ch in value)
        {
            if (ch < '0' || ch > '9')
                return false;
        }

        if (!long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var number))
            return false;

        if (number < 0 || number > MaxAmountVnd)
            return false;

        parsed = number;
        return true;
    }
}
