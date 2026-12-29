using System.Net;
using Application.Common.Localization;
using Application.Common.Models;
using Application.Handlers.SaasContracts.DTOs;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Services;
using Domain.Entities.Business;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.SaasContracts;

public class GetSaasReceiptsQueryHandler(
    ISaasPaymentScheduleRepository scheduleRepository,
    ISaasReceiptRepository receiptRepository)
    : IRequestHandler<GetSaasReceiptsQuery, AppResponse<List<SaasReceiptResponse>>>
{
    public async Task<AppResponse<List<SaasReceiptResponse>>> Handle(
        GetSaasReceiptsQuery request, CancellationToken cancellationToken)
    {
        if (!await scheduleRepository.AnyAsync(s => s.Id == request.ScheduleId, cancellationToken))
            return AppResponse<List<SaasReceiptResponse>>.Fail(L.Get("SaasSchedule_NotFound"), statusCode: HttpStatusCode.NotFound);

        var receipts = await receiptRepository.GetByScheduleIdAsync(request.ScheduleId, request.IncludeVoided, cancellationToken);
        return AppResponse<List<SaasReceiptResponse>>.Success(
            receipts.Select(SaasReceiptResponse.FromEntity).ToList());
    }
}

public class CreateSaasReceiptCommandHandler(
    ISaasContractRepository contractRepository,
    ISaasPaymentScheduleRepository scheduleRepository,
    ISaasReceiptRepository receiptRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<CreateSaasReceiptCommand, AppResponse<SaasReceiptResponse>>
{
    public async Task<AppResponse<SaasReceiptResponse>> Handle(
        CreateSaasReceiptCommand request, CancellationToken cancellationToken)
    {
        SaasReceipt? created = null;

        var result = await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var schedule = await scheduleRepository.GetForUpdateAsync(request.PaymentScheduleId, ct);
            if (schedule == null)
                return AppResponse.Fail(L.Get("SaasSchedule_NotFound"), statusCode: HttpStatusCode.NotFound);

            var contract = await contractRepository.GetForUpdateAsync(schedule.ContractId, ct);
            if (contract == null || contract.Status != SaasContractStatus.CONFIRMED)
                return AppResponse.Fail(L.Get("SaasReceipt_OnlyConfirmedContract"), statusCode: HttpStatusCode.Conflict);

            var alreadyCollected = await scheduleRepository.GetCollectedAmountAsync(schedule.Id, null, ct);
            if (alreadyCollected + request.Amount > schedule.Amount)
            {
                return AppResponse.Fail(
                    L.Get("SaasReceipt_TotalExceedsScheduleAmount", alreadyCollected + request.Amount, schedule.Amount),
                    statusCode: HttpStatusCode.BadRequest);
            }

            created = new SaasReceipt
            {
                PaymentScheduleId = schedule.Id,
                ReceivedDate = request.ReceivedDate,
                Amount = request.Amount,
                Reference = request.Reference,
                Notes = request.Notes,
                IsVoided = false
            };

            receiptRepository.Add(created);
            await receiptRepository.SaveChangesAsync(ct);
            return AppResponse.Success();
        }, cancellationToken: cancellationToken);

        if (!result.Result || created == null)
            return AppResponse<SaasReceiptResponse>.Fail(result.Message, statusCode: (HttpStatusCode)result.StatusCode);

        return AppResponse<SaasReceiptResponse>.Success(
            SaasReceiptResponse.FromEntity(created),
            statusCode: HttpStatusCode.Created);
    }
}

public class UpdateSaasReceiptCommandHandler(
    ISaasContractRepository contractRepository,
    ISaasPaymentScheduleRepository scheduleRepository,
    ISaasReceiptRepository receiptRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<UpdateSaasReceiptCommand, AppResponse<SaasReceiptResponse>>
{
    public async Task<AppResponse<SaasReceiptResponse>> Handle(
        UpdateSaasReceiptCommand request, CancellationToken cancellationToken)
    {
        SaasReceipt? updated = null;

        var result = await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var receipt = await receiptRepository.GetForUpdateAsync(request.Id, ct);
            if (receipt == null)
                return AppResponse.Fail(L.Get("SaasReceipt_NotFound"), statusCode: HttpStatusCode.NotFound);

            if (receipt.IsVoided)
                return AppResponse.Fail(L.Get("SaasReceipt_CannotEditVoided"), statusCode: HttpStatusCode.Conflict);

            var schedule = await scheduleRepository.GetForUpdateAsync(receipt.PaymentScheduleId, ct);
            if (schedule == null)
                return AppResponse.Fail(L.Get("SaasSchedule_NotFound"), statusCode: HttpStatusCode.NotFound);

            var contract = await contractRepository.GetForUpdateAsync(schedule.ContractId, ct);
            if (contract == null || contract.Status != SaasContractStatus.CONFIRMED)
                return AppResponse.Fail(L.Get("SaasReceipt_CannotEditCancelledContract"), statusCode: HttpStatusCode.Conflict);

            var otherCollected = await scheduleRepository.GetCollectedAmountAsync(schedule.Id, receipt.Id, ct);
            if (otherCollected + request.Amount > schedule.Amount)
            {
                return AppResponse.Fail(
                    L.Get("SaasReceipt_TotalExceedsScheduleAmount", otherCollected + request.Amount, schedule.Amount),
                    statusCode: HttpStatusCode.BadRequest);
            }

            receipt.ReceivedDate = request.ReceivedDate;
            receipt.Amount = request.Amount;
            receipt.Reference = request.Reference;
            receipt.Notes = request.Notes;
            receiptRepository.Update(receipt);
            await receiptRepository.SaveChangesAsync(ct);
            updated = receipt;
            return AppResponse.Success();
        }, cancellationToken: cancellationToken);

        if (!result.Result || updated == null)
            return AppResponse<SaasReceiptResponse>.Fail(result.Message, statusCode: (HttpStatusCode)result.StatusCode);

        return AppResponse<SaasReceiptResponse>.Success(SaasReceiptResponse.FromEntity(updated));
    }
}

public class VoidSaasReceiptCommandHandler(
    ISaasReceiptRepository receiptRepository,
    ICurrentUserService currentUserService,
    IDateTimeService dateTimeService,
    IUnitOfWork unitOfWork)
    : IRequestHandler<VoidSaasReceiptCommand, AppResponse<SaasReceiptResponse>>
{
    public async Task<AppResponse<SaasReceiptResponse>> Handle(
        VoidSaasReceiptCommand request, CancellationToken cancellationToken)
    {
        SaasReceipt? voided = null;

        var result = await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var receipt = await receiptRepository.GetForUpdateAsync(request.Id, ct);
            if (receipt == null)
                return AppResponse.Fail(L.Get("SaasReceipt_NotFound"), statusCode: HttpStatusCode.NotFound);

            if (receipt.IsVoided)
            {
                voided = receipt;
                return AppResponse.Success();
            }

            receipt.IsVoided = true;
            receipt.VoidedAt = dateTimeService.UtcNow;
            receipt.VoidedByUserId = currentUserService.UserId;
            receipt.VoidReason = request.Reason;
            receiptRepository.Update(receipt);
            await receiptRepository.SaveChangesAsync(ct);
            voided = receipt;
            return AppResponse.Success();
        }, cancellationToken: cancellationToken);

        if (!result.Result || voided == null)
            return AppResponse<SaasReceiptResponse>.Fail(result.Message, statusCode: (HttpStatusCode)result.StatusCode);

        return AppResponse<SaasReceiptResponse>.Success(SaasReceiptResponse.FromEntity(voided));
    }
}
