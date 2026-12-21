using System.Diagnostics;
using Microsoft.Extensions.Logging;
using OnePlatform.Clearing.Payments.Application.Errors;
using OnePlatform.Clearing.Payments.Application.Persistence;
using OnePlatform.Clearing.Payments.Application.Telemetry;
using OnePlatform.Clearing.Payments.Application.Validations;
using OnePlatform.Clearing.Payments.Domain.Entities;
using OnePlatform.Clearing.Payments.Domain.Enums;
using OnePlatform.Clearing.Payments.Domain.ValueObjects;
using OnePlatform.Clearing.Shared.Application.Abstractions;
using OnePlatform.Clearing.Shared.Application.Exceptions;
using OnePlatform.Clearing.Shared.Domain.Results;

namespace OnePlatform.Clearing.Payments.Application.Commands;

public sealed class ReceivePaymentHandler : ICommandHandler<ReceivePaymentCommand, PaymentId>
{
  private readonly IPaymentRepository _payments;
  private readonly IUnitOfWork _unitOfWork;
  private readonly TimeProvider _timeProvider;
  private readonly IReadOnlyCollection<IPaymentCheck> _checks;
  private readonly ILogger<ReceivePaymentHandler> _logger;

  public ReceivePaymentHandler(
    IPaymentRepository payments,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider,
    IEnumerable<IPaymentCheck> checks,
    ILogger<ReceivePaymentHandler> logger)
  {
    _payments = payments;
    _unitOfWork = unitOfWork;
    _timeProvider = timeProvider;
    // Duplicate goes first, so we can stop early.
    _checks = checks.OrderBy(c => c.Type != ValidationCheck.Duplicate).ToArray();
    _logger = logger;
  }

  public async Task<Result<PaymentId>> Handle(
    ReceivePaymentCommand command,
    CancellationToken ct = default)
  {
    using var activity = PaymentTelemetry.ActivitySource
      .StartActivity(PaymentTelemetry.Activities.ReceivePayment);
    activity?.SetTag(PaymentTelemetry.Tags.Operation, "receive");

    try
    {
      return await HandleCoreAsync(command, activity, ct);
    }
    catch (OperationCanceledException) when (ct.IsCancellationRequested)
    {
      throw;
    }
    catch (Exception ex)
    {
      ActivityException.RecordException(activity, ex);
      _logger.LogError(ex, "Unexpected error receiving payment.");
      throw;
    }
  }

  private async Task<Result<PaymentId>> HandleCoreAsync(
    ReceivePaymentCommand command,
    Activity? activity,
    CancellationToken ct)
  {
    var receivedAt = _timeProvider.GetUtcNow();

    // TODO: add a FundsCheck (IPaymentCheck) for debtor funds.

    // Step 1: create the payment (status: Pending).
    var result = Payment.Receive(
      command.MessageId,
      command.EndToEndId,
      command.Amount,
      command.SenderInstitutionId,
      command.Debtor,
      command.Creditor,
      command.Agents,
      command.InitiatedAt,
      receivedAt);

    if (result.IsFailure)
    {
      activity?.SetTag(PaymentTelemetry.Tags.Result, PaymentTelemetry.Results.InvalidDomain);
      return Result.Failure<PaymentId>(result.Error);
    }

    var payment = result.Value;

    // Step 2: run the checks and record their answers in the payment.
    activity?.SetTag(PaymentTelemetry.Tags.Validations, _checks.Count);
    var validation = await RunValidationsAsync(payment, activity, ct);

    if (validation.IsFailure)
    {
      var isDuplicate = validation.Error == PaymentApplicationErrors.PaymentAlreadyExists;
      activity?.SetTag(
        PaymentTelemetry.Tags.Result,
        isDuplicate
          ? PaymentTelemetry.Results.Duplicate
          : PaymentTelemetry.Results.ValidationFailed);

      if (isDuplicate)
      {
        activity?.SetTag(PaymentTelemetry.Tags.DuplicateSource, "check");
      }

      return Result.Failure<PaymentId>(validation.Error);
    }

    // Step 3: save once. The payment is now Validated or Rejected.
    await _payments.AddAsync(payment, ct);

    try
    {
      await _unitOfWork.SaveChangesAsync(ct);
    }
    catch (PersistenceConflictException ex)
      when (ex.ConstraintName == PaymentPersistenceConstraints.UniquePayment)
    {
      // Two identical requests arrived at the same time.
      activity?.SetTag(PaymentTelemetry.Tags.Result, PaymentTelemetry.Results.Duplicate);
      activity?.SetTag(PaymentTelemetry.Tags.DuplicateSource, "persistence_conflict");
      return Result.Failure<PaymentId>(PaymentApplicationErrors.PaymentAlreadyExists);
    }

    activity?.SetTag(PaymentTelemetry.Tags.Result, PaymentTelemetry.Results.Success);
    activity?.SetTag(
      PaymentTelemetry.Tags.Status,
      payment.Status.ToString().ToLowerInvariant());

    return Result.Success(payment.Id);
  }

  private async Task<Result> RunValidationsAsync(
    Payment payment,
    Activity? activity,
    CancellationToken ct)
  {
    // One at a time on purpose: safe if the checks share a DbContext.
    foreach (var check in _checks)
    {
      var answer = await RunCheckAsync(check, payment, activity, ct);
      if (answer.IsFailure)
        return Result.Failure(answer.Error);

      var recorded = payment.RecordValidationResult(
        check.Type,
        answer.Value,
        _timeProvider.GetUtcNow());
      if (recorded.IsFailure)
        return recorded;

      if (check.Type == ValidationCheck.Duplicate
          && answer.Value == ValidationOutcome.Fail)
        return Result.Failure(PaymentApplicationErrors.PaymentAlreadyExists);
    }

    // If a check is not registered, this returns ValidationIncomplete.
    return payment.CompleteValidation(_timeProvider.GetUtcNow());
  }

  // "The check couldn't answer" is not the same as "the check said no".
  private async Task<Result<ValidationOutcome>> RunCheckAsync(
    IPaymentCheck check,
    Payment payment,
    Activity? activity,
    CancellationToken ct)
  {
    try
    {
      var outcome = await check.RunAsync(payment, ct);
      return Result.Success(outcome);
    }
    catch (PaymentCheckUnavailableException ex)
    {
      ActivityException.RecordException(activity, ex);
      _logger.LogError(ex, "Payment check {Check} is unavailable.", check.Type);

      return Result.Failure<ValidationOutcome>(
        PaymentApplicationErrors.CheckUnavailable(check.Type));
    }
  }

}