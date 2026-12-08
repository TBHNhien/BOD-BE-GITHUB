using Application.Common.Models;
using Application.Handlers.MonthlyMetrics.DTOs;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.MonthlyMetrics.Commands.UpsertMonthlyMetricSheet;

public class UpsertMonthlyMetricSheetCommandHandler(
    IMonthlyMetricSheetRepository repository,
    ICompanyExpenseRepository companyExpenseRepository,
    ICompanyExpenseCategoryRepository companyExpenseCategoryRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<UpsertMonthlyMetricSheetCommand, AppResponse<MonthlyMetricSheetResponse>>
{
    public async Task<AppResponse<MonthlyMetricSheetResponse>> Handle(
        UpsertMonthlyMetricSheetCommand request, CancellationToken cancellationToken)
    {
        var response = await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var entered = request.Values
                .Where(x => x.Value.HasValue)
                .ToDictionary(x => x.Key, x => x.Value!.Value, StringComparer.Ordinal);
            var hasContent = entered.Count > 0 || request.Notes != null || request.ClosingStatus != null;

            var sheet = await repository.GetForUpdateAsync(request.PeriodStart, request.Section, ct);
            if (sheet == null)
            {
                if (!hasContent)
                    return MonthlyMetricSheetResponse.Empty(request.PeriodStart, request.Section);

                sheet = new MonthlyMetricSheet { PeriodStart = request.PeriodStart, Section = request.Section };
                repository.Add(sheet);
            }
            else if (!hasContent)
            {
                // Clearing every field returns the section to "not entered".
                repository.Remove(sheet);
                await repository.SaveChangesAsync(ct);
                return MonthlyMetricSheetResponse.Empty(request.PeriodStart, request.Section);
            }

            sheet.ClosingStatus = request.ClosingStatus;
            sheet.Notes = request.Notes;

            foreach (var stale in sheet.Values.Where(x => !entered.ContainsKey(x.MetricCode)).ToList())
                sheet.Values.Remove(stale);
            foreach (var (code, amount) in entered)
            {
                var existing = sheet.Values.FirstOrDefault(x => x.MetricCode == code);
                if (existing == null)
                    sheet.Values.Add(new MonthlyMetricValue { MetricCode = code, Value = amount });
                else
                    existing.Value = amount;
            }

            // A change to the figures alone must still refresh who last saved the section.
            repository.MarkModified(sheet);
            await repository.SaveChangesAsync(ct);
            return MonthlyMetricSheetResponse.From(sheet);
        }, cancellationToken: cancellationToken);

        if (request.Section == MonthlyMetricSection.PERSONNEL_COST)
        {
            var personnelExpenseByMonth = await MonthlyPersonnelCostTotal.LoadByMonthAsync(
                companyExpenseRepository, companyExpenseCategoryRepository,
                request.PeriodStart, request.PeriodStart, cancellationToken);
            if (personnelExpenseByMonth.TryGetValue(request.PeriodStart, out var total))
                response.Values[MonthlyPersonnelCostTotal.Code] = total;
        }

        return AppResponse<MonthlyMetricSheetResponse>.Success(response);
    }
}
