using System.Globalization;
using Domain.Entities.Business;
using Domain.Enums;

namespace Application.Handlers.Aop.DTOs;

internal static class AopReportCalculator
{
    public static AopPlanResponse BuildPlanResponse(
        AopPlan? plan,
        int year,
        IReadOnlyList<CompanyExpenseCategory> allCategories,
        bool includeSummary = false)
    {
        var visibleCategories = ResolveVisibleCategories(plan, allCategories);
        var monthByNumber = plan?.Months.ToDictionary(m => m.Month) ?? [];
        var allDocuments = BuildDocumentDtos(plan, year);
        var docsByMonth = allDocuments
            .GroupBy(d => d.Month)
            .ToDictionary(g => g.Key, g => g.ToList());

        var months = new List<AopPlanMonthDto>(12);
        for (var m = 1; m <= 12; m++)
        {
            monthByNumber.TryGetValue(m, out var monthEntity);
            var revenueBySource = monthEntity?.Revenues.ToDictionary(r => r.Source) ?? [];
            var expenseByCategoryId = monthEntity?.Expenses.ToDictionary(e => e.CategoryId) ?? [];

            var revenues = AopConstants.RevenueSources.Select(src =>
            {
                revenueBySource.TryGetValue(src.Source, out var rev);
                return new AopPlanRevenueDto(
                    rev?.Id,
                    src.Code,
                    src.Name,
                    src.SortOrder,
                    rev?.AmountVnd?.ToString(CultureInfo.InvariantCulture));
            }).ToList();

            var expenses = visibleCategories.Select(cat =>
            {
                expenseByCategoryId.TryGetValue(cat.Id, out var expense);
                return new AopPlanExpenseDto(
                    expense?.Id,
                    cat.Id,
                    cat.Code,
                    cat.Name,
                    cat.SortOrder,
                    expense?.AmountVnd?.ToString(CultureInfo.InvariantCulture));
            }).ToList();

            var monthDocs = docsByMonth.GetValueOrDefault(m, []);

            months.Add(new AopPlanMonthDto(
                m,
                revenues,
                expenses,
                monthDocs,
                monthEntity?.Note ?? string.Empty));
        }

        AopSummaryDto? summary = includeSummary
            ? BuildYearSummary(plan)
            : null;

        return new AopPlanResponse(
            plan?.Id,
            year,
            plan?.Currency ?? AopConstants.DefaultCurrency,
            plan?.CompanyCode ?? AopConstants.DefaultCompanyCode,
            plan?.Version,
            plan?.CreatedAt,
            plan?.CreatorId?.ToString(CultureInfo.InvariantCulture),
            plan?.LastModifiedAt ?? plan?.CreatedAt,
            (plan?.LastModifierId ?? plan?.CreatorId)?.ToString(CultureInfo.InvariantCulture),
            months,
            allDocuments,
            summary);
    }

    public static AopReportResponse BuildReportResponse(
        AopPlan? plan,
        int year,
        AopReportPeriod period,
        int? requestedMonth,
        IReadOnlyList<CompanyExpenseCategory> allCategories)
    {
        var visibleCategories = ResolveVisibleCategories(plan, allCategories);
        var categoryById = visibleCategories.ToDictionary(c => c.Id);
        var monthByNumber = plan?.Months.ToDictionary(m => m.Month) ?? [];
        var allDocuments = BuildDocumentDtos(plan, year);
        var docsByMonth = allDocuments
            .GroupBy(d => d.Month)
            .ToDictionary(g => g.Key, g => g.ToList());

        var monthItems = new List<AopReportMonthItemDto>(12);
        var monthSummaries = new Dictionary<int, AopSummaryDto>(12);

        for (var m = 1; m <= 12; m++)
        {
            monthByNumber.TryGetValue(m, out var monthEntity);
            var summary = BuildMonthSummary(monthEntity);
            monthSummaries[m] = summary;

            var largest = ResolveLargestExpense(monthEntity, categoryById);
            var monthDocCount = docsByMonth.TryGetValue(m, out var mDocs) ? mDocs.Count : 0;

            monthItems.Add(new AopReportMonthItemDto(
                m,
                summary.ExpectedRevenueVnd,
                summary.PlannedExpenseVnd,
                summary.PlannedBalanceVnd,
                summary.HasRevenueData,
                summary.HasExpenseData,
                summary.IsBalanceAvailable,
                largest,
                monthDocCount));
        }

        if (period == AopReportPeriod.Year)
        {
            var yearSummary = BuildYearSummary(plan);
            var yearRevenueStructure = BuildRevenueStructure(plan?.Months ?? []);
            var yearExpenseStructure = BuildExpenseStructure(plan?.Months ?? [], visibleCategories);

            return new AopReportResponse(
                year,
                "year",
                null,
                plan?.Currency ?? AopConstants.DefaultCurrency,
                plan?.Id,
                plan?.Version,
                plan?.LastModifiedAt ?? plan?.CreatedAt,
                yearSummary,
                yearRevenueStructure,
                yearExpenseStructure,
                monthItems,
                null,
                allDocuments);
        }

        var targetMonth = requestedMonth!.Value;
        monthByNumber.TryGetValue(targetMonth, out var selectedMonthEntity);
        var selectedMonthSummary = monthSummaries[targetMonth];
        var selectedMonthList = selectedMonthEntity != null ? new[] { selectedMonthEntity } : [];
        var monthRevenueStructure = BuildRevenueStructure(selectedMonthList);
        var monthExpenseStructure = BuildExpenseStructure(selectedMonthList, visibleCategories);
        var selectedMonthDocs = docsByMonth.GetValueOrDefault(targetMonth, []);

        var selectedRevenueBySource = selectedMonthEntity?.Revenues.ToDictionary(r => r.Source) ?? [];
        var detailRevenues = AopConstants.RevenueSources.Select(src =>
        {
            selectedRevenueBySource.TryGetValue(src.Source, out var rev);
            var hasData = rev?.AmountVnd.HasValue == true;
            return new AopMonthlyDetailRevenueDto(
                src.Code,
                src.Name,
                src.SortOrder,
                hasData ? rev!.AmountVnd!.Value.ToString(CultureInfo.InvariantCulture) : null,
                hasData);
        }).ToList();

        var selectedExpenseByCategoryId = selectedMonthEntity?.Expenses.ToDictionary(e => e.CategoryId) ?? [];
        var detailExpenses = visibleCategories.Select(cat =>
        {
            selectedExpenseByCategoryId.TryGetValue(cat.Id, out var expense);
            var hasData = expense?.AmountVnd.HasValue == true;
            return new AopMonthlyDetailExpenseDto(
                cat.Id,
                cat.Code,
                cat.Name,
                cat.SortOrder,
                hasData ? expense!.AmountVnd!.Value.ToString(CultureInfo.InvariantCulture) : null,
                hasData);
        }).ToList();

        var monthlyDetail = new AopMonthlyDetailDto(
            targetMonth,
            selectedMonthEntity?.Note ?? string.Empty,
            detailRevenues,
            detailExpenses,
            selectedMonthDocs,
            selectedMonthSummary);

        return new AopReportResponse(
            year,
            "month",
            targetMonth,
            plan?.Currency ?? AopConstants.DefaultCurrency,
            plan?.Id,
            plan?.Version,
            plan?.LastModifiedAt ?? plan?.CreatedAt,
            selectedMonthSummary,
            monthRevenueStructure,
            monthExpenseStructure,
            monthItems,
            monthlyDetail,
            selectedMonthDocs);
    }

    public static AopDocumentDto ToDocumentDto(AopPlanDocument document, int year) =>
        new(
            document.Id,
            document.PlanId,
            document.Month,
            AopConstants.ToApiGroup(document.Group),
            string.IsNullOrWhiteSpace(document.DisplayName)
                ? (document.FileAttachment?.FileName ?? string.Empty)
                : document.DisplayName,
            document.FileAttachmentId,
            document.FileAttachment?.FileName ?? string.Empty,
            document.FileAttachment?.ContentType ?? "application/octet-stream",
            document.FileAttachment?.Size ?? 0,
            document.CreatedAt ?? DateTime.UtcNow,
            document.CreatorId?.ToString(CultureInfo.InvariantCulture),
            AopFileValidation.CanPreview(document.FileAttachment?.ContentType),
            AopConstants.BuildDownloadUrl(year, document.FileAttachmentId));

    private static List<CompanyExpenseCategory> ResolveVisibleCategories(
        AopPlan? plan,
        IReadOnlyList<CompanyExpenseCategory> allCategories)
    {
        var referencedCategoryIds = plan?.Months
            .SelectMany(m => m.Expenses)
            .Where(e => e.AmountVnd.HasValue)
            .Select(e => e.CategoryId)
            .ToHashSet() ?? [];

        return allCategories
            .Where(c => (c.DeletedAt == null && c.IsActive) || referencedCategoryIds.Contains(c.Id))
            .OrderBy(c => c.SortOrder)
            .ThenBy(c => c.Name)
            .ThenBy(c => c.Id)
            .ToList();
    }

    private static AopSummaryDto BuildMonthSummary(AopPlanMonth? month)
    {
        if (month == null)
            return new AopSummaryDto(null, null, null, false, false, false, 0, 0, 0, 0);

        var enteredRevenues = month.Revenues.Where(r => r.AmountVnd.HasValue).ToList();
        var hasRevenue = enteredRevenues.Count > 0;
        decimal revenueSum = 0m;
        if (hasRevenue)
        {
            foreach (var rev in enteredRevenues)
                revenueSum += rev.AmountVnd!.Value;
        }

        var enteredExpenses = month.Expenses.Where(e => e.AmountVnd.HasValue).ToList();
        var hasExpense = enteredExpenses.Count > 0;
        decimal expenseSum = 0m;
        if (hasExpense)
        {
            foreach (var exp in enteredExpenses)
                expenseSum += exp.AmountVnd!.Value;
        }

        var isBalanceAvailable = hasRevenue && hasExpense;
        decimal? balance = isBalanceAvailable ? revenueSum - expenseSum : null;

        var enteredMonthCount = (hasRevenue || hasExpense) ? 1 : 0;
        var fullyEnteredMonthCount = isBalanceAvailable ? 1 : 0;

        return new AopSummaryDto(
            hasRevenue ? FormatIntegerDecimal(revenueSum) : null,
            hasExpense ? FormatIntegerDecimal(expenseSum) : null,
            balance.HasValue ? FormatIntegerDecimal(balance.Value) : null,
            hasRevenue,
            hasExpense,
            isBalanceAvailable,
            enteredRevenues.Select(r => r.Source).Distinct().Count(),
            enteredExpenses.Select(e => e.CategoryId).Distinct().Count(),
            enteredMonthCount,
            fullyEnteredMonthCount);
    }

    private static AopSummaryDto BuildYearSummary(AopPlan? plan)
    {
        if (plan == null)
            return new AopSummaryDto(null, null, null, false, false, false, 0, 0, 0, 0);

        var hasRevenue = false;
        decimal revenueSum = 0m;
        var enteredSources = new HashSet<AopRevenueSource>();

        var hasExpense = false;
        decimal expenseSum = 0m;
        var enteredCategoryIds = new HashSet<ulong>();

        var enteredMonthCount = 0;
        var fullyEnteredMonthCount = 0;

        foreach (var month in plan.Months)
        {
            var monthEnteredRevenues = month.Revenues.Where(r => r.AmountVnd.HasValue).ToList();
            var monthHasRevenue = monthEnteredRevenues.Count > 0;
            if (monthHasRevenue)
            {
                hasRevenue = true;
                foreach (var rev in monthEnteredRevenues)
                {
                    revenueSum += rev.AmountVnd!.Value;
                    enteredSources.Add(rev.Source);
                }
            }

            var monthEnteredExpenses = month.Expenses.Where(e => e.AmountVnd.HasValue).ToList();
            var monthHasExpense = monthEnteredExpenses.Count > 0;
            if (monthHasExpense)
            {
                hasExpense = true;
                foreach (var exp in monthEnteredExpenses)
                {
                    expenseSum += exp.AmountVnd!.Value;
                    enteredCategoryIds.Add(exp.CategoryId);
                }
            }

            if (monthHasRevenue || monthHasExpense)
                enteredMonthCount++;
            if (monthHasRevenue && monthHasExpense)
                fullyEnteredMonthCount++;
        }

        var isBalanceAvailable = hasRevenue && hasExpense;
        decimal? balance = isBalanceAvailable ? revenueSum - expenseSum : null;

        return new AopSummaryDto(
            hasRevenue ? FormatIntegerDecimal(revenueSum) : null,
            hasExpense ? FormatIntegerDecimal(expenseSum) : null,
            balance.HasValue ? FormatIntegerDecimal(balance.Value) : null,
            hasRevenue,
            hasExpense,
            isBalanceAvailable,
            enteredSources.Count,
            enteredCategoryIds.Count,
            enteredMonthCount,
            fullyEnteredMonthCount);
    }

    private static List<AopRevenueStructureItemDto> BuildRevenueStructure(
        IEnumerable<AopPlanMonth> months)
    {
        var amountBySource = new Dictionary<AopRevenueSource, decimal>();
        var hasDataBySource = new HashSet<AopRevenueSource>();
        decimal totalRevenue = 0m;

        foreach (var month in months)
        {
            foreach (var rev in month.Revenues)
            {
                if (!rev.AmountVnd.HasValue)
                    continue;

                hasDataBySource.Add(rev.Source);
                amountBySource.TryGetValue(rev.Source, out var current);
                amountBySource[rev.Source] = current + rev.AmountVnd.Value;
                totalRevenue += rev.AmountVnd.Value;
            }
        }

        return AopConstants.RevenueSources.Select(src =>
        {
            var hasData = hasDataBySource.Contains(src.Source);
            var amount = amountBySource.GetValueOrDefault(src.Source, 0m);
            var percentage = totalRevenue > 0m
                ? Math.Round(amount * 100m / totalRevenue, 2, MidpointRounding.AwayFromZero)
                : 0m;

            return new AopRevenueStructureItemDto(
                src.Code,
                src.Name,
                src.SortOrder,
                hasData ? FormatIntegerDecimal(amount) : null,
                percentage,
                hasData);
        }).ToList();
    }

    private static List<AopExpenseStructureItemDto> BuildExpenseStructure(
        IEnumerable<AopPlanMonth> months,
        IReadOnlyList<CompanyExpenseCategory> visibleCategories)
    {
        var amountByCategory = new Dictionary<ulong, decimal>();
        var hasDataByCategory = new HashSet<ulong>();
        decimal totalExpense = 0m;

        foreach (var month in months)
        {
            foreach (var exp in month.Expenses)
            {
                if (!exp.AmountVnd.HasValue)
                    continue;

                hasDataByCategory.Add(exp.CategoryId);
                amountByCategory.TryGetValue(exp.CategoryId, out var current);
                amountByCategory[exp.CategoryId] = current + exp.AmountVnd.Value;
                totalExpense += exp.AmountVnd.Value;
            }
        }

        return visibleCategories.Select(cat =>
        {
            var hasData = hasDataByCategory.Contains(cat.Id);
            var amount = amountByCategory.GetValueOrDefault(cat.Id, 0m);
            var percentage = totalExpense > 0m
                ? Math.Round(amount * 100m / totalExpense, 2, MidpointRounding.AwayFromZero)
                : 0m;

            return new AopExpenseStructureItemDto(
                cat.Id,
                cat.Code,
                cat.Name,
                cat.SortOrder,
                hasData ? FormatIntegerDecimal(amount) : null,
                percentage,
                hasData);
        }).ToList();
    }

    private static AopLargestExpenseDto? ResolveLargestExpense(
        AopPlanMonth? month,
        IReadOnlyDictionary<ulong, CompanyExpenseCategory> categoryById)
    {
        if (month == null)
            return null;

        var best = month.Expenses
            .Where(e => e.AmountVnd is > 0 && categoryById.ContainsKey(e.CategoryId))
            .Select(e => new { Expense = e, Category = categoryById[e.CategoryId] })
            .OrderByDescending(x => x.Expense.AmountVnd!.Value)
            .ThenBy(x => x.Category.SortOrder)
            .ThenBy(x => x.Category.Id)
            .FirstOrDefault();

        if (best == null)
            return null;

        return new AopLargestExpenseDto(
            best.Category.Id,
            best.Category.Code,
            best.Category.Name,
            best.Expense.AmountVnd!.Value.ToString(CultureInfo.InvariantCulture));
    }

    private static List<AopDocumentDto> BuildDocumentDtos(AopPlan? plan, int year)
    {
        if (plan == null)
            return [];

        return plan.Documents
            .OrderBy(d => d.Month)
            .ThenBy(d => d.CreatedAt)
            .ThenBy(d => d.Id)
            .Select(d => ToDocumentDto(d, year))
            .ToList();
    }

    private static string FormatIntegerDecimal(decimal value) =>
        decimal.Truncate(value).ToString("0", CultureInfo.InvariantCulture);
}
