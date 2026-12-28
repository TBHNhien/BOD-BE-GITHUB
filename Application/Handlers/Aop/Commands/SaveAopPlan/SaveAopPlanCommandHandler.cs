using System.Net;
using Application.Common.Models;
using Application.Handlers.Aop.DTOs;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.Aop.Commands.SaveAopPlan;

public sealed class SaveAopPlanCommandHandler(
    IAopPlanRepository planRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<SaveAopPlanCommand, AppResponse<AopPlanResponse>>
{
    public async Task<AppResponse<AopPlanResponse>> Handle(
        SaveAopPlanCommand request, CancellationToken cancellationToken)
    {
        var payload = request.Payload;

        var allCategories = await planRepository.GetExpenseCategoriesAsync(
            includeInactiveAndDeleted: true, cancellationToken);
        var categoryById = allCategories.ToDictionary(c => c.Id);

        return await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var plan = await planRepository.GetForUpdateByCompanyAndYearAsync(
                AopConstants.DefaultCompanyCode, request.Year, ct);

            var versionError = ValidateExpectedVersion(plan, payload.ExpectedVersion);
            if (versionError != null)
                return versionError;

            var existingPlanCategoryIds = plan?.Months
                .SelectMany(m => m.Expenses)
                .Select(e => e.CategoryId)
                .ToHashSet() ?? [];

            foreach (var month in payload.Months)
            {
                foreach (var exp in month.Expenses)
                {
                    if (!categoryById.TryGetValue(exp.CategoryId, out var cat))
                        return AppResponse<AopPlanResponse>.Fail(
                            $"Nhóm chi phí #{exp.CategoryId} không tồn tại.",
                            statusCode: HttpStatusCode.BadRequest);

                    var isActive = cat.DeletedAt == null && cat.IsActive;
                    if (!isActive && !existingPlanCategoryIds.Contains(cat.Id))
                        return AppResponse<AopPlanResponse>.Fail(
                            $"Nhóm chi phí '{cat.Name}' đang ngưng sử dụng.",
                            statusCode: HttpStatusCode.BadRequest);
                }
            }

            if (plan == null)
            {
                plan = new AopPlan
                {
                    CompanyCode = AopConstants.DefaultCompanyCode,
                    Year = request.Year,
                    Currency = AopConstants.DefaultCurrency,
                    Version = Guid.NewGuid().ToString("N")
                };
                planRepository.Add(plan);
            }
            else
            {
                plan.Version = Guid.NewGuid().ToString("N");
            }

            var existingMonthsByNumber = plan.Months.ToDictionary(m => m.Month);
            foreach (var monthInput in payload.Months.OrderBy(m => m.Month))
            {
                if (!existingMonthsByNumber.TryGetValue(monthInput.Month, out var monthEntity))
                {
                    monthEntity = new AopPlanMonth
                    {
                        Month = monthInput.Month,
                        Note = string.IsNullOrEmpty(monthInput.Note) ? null : monthInput.Note
                    };
                    plan.Months.Add(monthEntity);
                }
                else
                {
                    monthEntity.Note = string.IsNullOrEmpty(monthInput.Note) ? null : monthInput.Note;
                }

                // Reconcile 3 revenue sources.
                var existingRevenuesBySource = monthEntity.Revenues.ToDictionary(r => r.Source);
                var incomingSources = new HashSet<AopRevenueSource>();

                foreach (var revInput in monthInput.Revenues)
                {
                    AopConstants.TryParseRevenueSource(revInput.SourceCode, out var source);
                    AopConstants.TryParseNullableAmountVnd(revInput.AmountVnd, out var amountVnd);
                    incomingSources.Add(source);

                    if (existingRevenuesBySource.TryGetValue(source, out var existingRev))
                    {
                        existingRev.AmountVnd = amountVnd;
                    }
                    else if (amountVnd.HasValue)
                    {
                        monthEntity.Revenues.Add(new AopPlanRevenue
                        {
                            Source = source,
                            AmountVnd = amountVnd
                        });
                    }
                }

                foreach (var toRemove in monthEntity.Revenues.Where(r => !incomingSources.Contains(r.Source)).ToList())
                    monthEntity.Revenues.Remove(toRemove);

                // Reconcile expenses by company_expense_categories.
                var existingExpensesByCatId = monthEntity.Expenses.ToDictionary(e => e.CategoryId);
                var incomingCatIds = new HashSet<ulong>();

                foreach (var expInput in monthInput.Expenses)
                {
                    AopConstants.TryParseNullableAmountVnd(expInput.AmountVnd, out var amountVnd);
                    incomingCatIds.Add(expInput.CategoryId);

                    if (existingExpensesByCatId.TryGetValue(expInput.CategoryId, out var existingExp))
                    {
                        existingExp.AmountVnd = amountVnd;
                    }
                    else if (amountVnd.HasValue)
                    {
                        monthEntity.Expenses.Add(new AopPlanExpense
                        {
                            CategoryId = expInput.CategoryId,
                            AmountVnd = amountVnd
                        });
                    }
                }

                foreach (var toRemove in monthEntity.Expenses.Where(e => !incomingCatIds.Contains(e.CategoryId)).ToList())
                    monthEntity.Expenses.Remove(toRemove);
            }

            await planRepository.SaveChangesAsync(ct);

            var response = AopReportCalculator.BuildPlanResponse(
                plan, request.Year, allCategories, includeSummary: true);

            return AppResponse<AopPlanResponse>.Success(response);
        }, cancellationToken: cancellationToken);
    }

    private static AppResponse<AopPlanResponse>? ValidateExpectedVersion(AopPlan? plan, string? expectedVersion)
    {
        if (plan == null)
        {
            if (!string.IsNullOrWhiteSpace(expectedVersion))
                return AppResponse<AopPlanResponse>.Fail(
                    "Kế hoạch chưa tồn tại nhưng yêu cầu lại truyền expectedVersion. Vui lòng tải lại.",
                    statusCode: HttpStatusCode.Conflict);
            return null;
        }

        if (string.IsNullOrWhiteSpace(expectedVersion)
            || !string.Equals(plan.Version, expectedVersion, StringComparison.Ordinal))
        {
            return AppResponse<AopPlanResponse>.Fail(
                "Kế hoạch đã được người khác cập nhật. Vui lòng tải lại dữ liệu mới nhất trước khi lưu.",
                statusCode: HttpStatusCode.Conflict);
        }

        return null;
    }
}
