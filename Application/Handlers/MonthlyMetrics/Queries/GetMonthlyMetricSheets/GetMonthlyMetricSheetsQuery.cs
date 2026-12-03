using Application.Common.Models;
using Application.Handlers.MonthlyMetrics.DTOs;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.MonthlyMetrics.Queries.GetMonthlyMetricSheets;

/// <summary>Sheets whose month lies between <c>From</c> and <c>To</c>, both the first day of a month.</summary>
public record GetMonthlyMetricSheetsQuery(DateOnly From, DateOnly To, MonthlyMetricSection? Section = null)
    : IRequest<AppResponse<List<MonthlyMetricSheetResponse>>>;
