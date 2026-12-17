using System.Net;
using Application.Common.Models;
using Application.Handlers.SaasContracts.DTOs;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Services;
using Domain.Entities.Business;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.SaasContracts;

public class GetSaasPaymentSchedulesQueryHandler(
    ISaasContractRepository contractRepository,
    ISaasPaymentScheduleRepository scheduleRepository,
    IDateTimeService dateTimeService)
    : IRequestHandler<GetSaasPaymentSchedulesQuery, AppResponse<List<SaasPaymentScheduleResponse>>>
{
    public async Task<AppResponse<List<SaasPaymentScheduleResponse>>> Handle(
        GetSaasPaymentSchedulesQuery request, CancellationToken cancellationToken)
    {
        if (!await contractRepository.AnyAsync(c => c.Id == request.ContractId, cancellationToken))
            return AppResponse<List<SaasPaymentScheduleResponse>>.Fail("Không tìm thấy hợp đồng SaaS.", statusCode: HttpStatusCode.NotFound);

        var today = DateOnly.FromDateTime(dateTimeService.SeaNow);
        var schedules = await scheduleRepository.GetByContractIdWithReceiptsAsync(request.ContractId, cancellationToken);
        return AppResponse<List<SaasPaymentScheduleResponse>>.Success(
            schedules.Select(s => SaasPaymentScheduleResponse.FromEntity(s, today, includeReceipts: true)).ToList());
    }
}

public class CreateSaasPaymentScheduleCommandHandler(
    ISaasContractRepository contractRepository,
    ISaasPaymentScheduleRepository scheduleRepository,
    IDateTimeService dateTimeService,
    IUnitOfWork unitOfWork)
    : IRequestHandler<CreateSaasPaymentScheduleCommand, AppResponse<SaasPaymentScheduleResponse>>
{
    public async Task<AppResponse<SaasPaymentScheduleResponse>> Handle(
        CreateSaasPaymentScheduleCommand request, CancellationToken cancellationToken)
    {
        ulong? createdId = null;

        var result = await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var contract = await contractRepository.GetForUpdateAsync(request.ContractId, ct);
            if (contract == null)
                return AppResponse.Fail("Không tìm thấy hợp đồng SaaS.", statusCode: HttpStatusCode.NotFound);

            if (contract.Status != SaasContractStatus.CONFIRMED)
                return AppResponse.Fail("Chỉ được thêm kỳ phải thu cho hợp đồng đang xác nhận (CONFIRMED).", statusCode: HttpStatusCode.Conflict);

            var currentScheduled = await contractRepository.GetScheduledAmountAsync(contract.Id, null, ct);
            if (currentScheduled + request.Amount > contract.ContractValue)
            {
                return AppResponse.Fail(
                    $"Tổng số tiền các kỳ phải thu ({currentScheduled + request.Amount:N0}) vượt quá giá trị hợp đồng ({contract.ContractValue:N0}).",
                    statusCode: HttpStatusCode.BadRequest);
            }

            var schedule = new SaasPaymentSchedule
            {
                ContractId = contract.Id,
                Title = request.Title,
                ServiceFrom = request.ServiceFrom,
                ServiceTo = request.ServiceTo,
                DueDate = request.DueDate,
                Amount = request.Amount,
                Notes = request.Notes
            };

            scheduleRepository.Add(schedule);
            await scheduleRepository.SaveChangesAsync(ct);
            createdId = schedule.Id;
            return AppResponse.Success();
        }, cancellationToken: cancellationToken);

        if (!result.Result || !createdId.HasValue)
            return AppResponse<SaasPaymentScheduleResponse>.Fail(result.Message, statusCode: (HttpStatusCode)result.StatusCode);

        var created = await scheduleRepository.GetDetailsAsync(createdId.Value, cancellationToken);
        var today = DateOnly.FromDateTime(dateTimeService.SeaNow);
        return AppResponse<SaasPaymentScheduleResponse>.Success(
            SaasPaymentScheduleResponse.FromEntity(created!, today, includeReceipts: true),
            statusCode: HttpStatusCode.Created);
    }
}

public class UpdateSaasPaymentScheduleCommandHandler(
    ISaasContractRepository contractRepository,
    ISaasPaymentScheduleRepository scheduleRepository,
    IDateTimeService dateTimeService,
    IUnitOfWork unitOfWork)
    : IRequestHandler<UpdateSaasPaymentScheduleCommand, AppResponse<SaasPaymentScheduleResponse>>
{
    public async Task<AppResponse<SaasPaymentScheduleResponse>> Handle(
        UpdateSaasPaymentScheduleCommand request, CancellationToken cancellationToken)
    {
        var result = await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var schedule = await scheduleRepository.GetForUpdateAsync(request.Id, ct);
            if (schedule == null)
                return AppResponse.Fail("Không tìm thấy kỳ phải thu.", statusCode: HttpStatusCode.NotFound);

            var contract = await contractRepository.GetForUpdateAsync(schedule.ContractId, ct);
            if (contract == null)
                return AppResponse.Fail("Không tìm thấy hợp đồng SaaS.", statusCode: HttpStatusCode.NotFound);

            if (contract.Status != SaasContractStatus.CONFIRMED)
                return AppResponse.Fail("Không thể sửa kỳ phải thu của hợp đồng đã hủy.", statusCode: HttpStatusCode.Conflict);

            var paidAmount = await scheduleRepository.GetCollectedAmountAsync(schedule.Id, null, ct);
            if (request.Amount < paidAmount)
            {
                return AppResponse.Fail(
                    $"Số tiền phải thu của kỳ ({request.Amount:N0}) không được nhỏ hơn số tiền đã thu ({paidAmount:N0}).",
                    statusCode: HttpStatusCode.BadRequest);
            }

            var otherScheduled = await contractRepository.GetScheduledAmountAsync(contract.Id, schedule.Id, ct);
            if (otherScheduled + request.Amount > contract.ContractValue)
            {
                return AppResponse.Fail(
                    $"Tổng số tiền các kỳ phải thu ({otherScheduled + request.Amount:N0}) vượt quá giá trị hợp đồng ({contract.ContractValue:N0}).",
                    statusCode: HttpStatusCode.BadRequest);
            }

            schedule.Title = request.Title;
            schedule.ServiceFrom = request.ServiceFrom;
            schedule.ServiceTo = request.ServiceTo;
            schedule.DueDate = request.DueDate;
            schedule.Amount = request.Amount;
            schedule.Notes = request.Notes;
            scheduleRepository.Update(schedule);
            await scheduleRepository.SaveChangesAsync(ct);
            return AppResponse.Success();
        }, cancellationToken: cancellationToken);

        if (!result.Result)
            return AppResponse<SaasPaymentScheduleResponse>.Fail(result.Message, statusCode: (HttpStatusCode)result.StatusCode);

        var updated = await scheduleRepository.GetDetailsAsync(request.Id, cancellationToken);
        var today = DateOnly.FromDateTime(dateTimeService.SeaNow);
        return AppResponse<SaasPaymentScheduleResponse>.Success(
            SaasPaymentScheduleResponse.FromEntity(updated!, today, includeReceipts: true));
    }
}

public class DeleteSaasPaymentScheduleCommandHandler(
    ISaasPaymentScheduleRepository scheduleRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<DeleteSaasPaymentScheduleCommand, AppResponse>
{
    public Task<AppResponse> Handle(DeleteSaasPaymentScheduleCommand request, CancellationToken cancellationToken) =>
        unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var schedule = await scheduleRepository.GetForUpdateAsync(request.Id, ct);
            if (schedule == null)
                return AppResponse.Fail("Không tìm thấy kỳ phải thu.", statusCode: HttpStatusCode.NotFound);

            var paidAmount = await scheduleRepository.GetCollectedAmountAsync(schedule.Id, null, ct);
            if (paidAmount > 0m)
            {
                return AppResponse.Fail(
                    "Không thể xóa kỳ phải thu đã có giao dịch thực thu hợp lệ. Vui lòng void các giao dịch thu trước.",
                    statusCode: HttpStatusCode.Conflict);
            }

            scheduleRepository.Remove(schedule);
            await scheduleRepository.SaveChangesAsync(ct);
            return AppResponse.Success("Xóa kỳ phải thu thành công.");
        }, cancellationToken: cancellationToken);
}
