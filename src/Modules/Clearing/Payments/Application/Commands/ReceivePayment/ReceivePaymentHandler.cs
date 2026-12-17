using OnePlatform.Clearing.Payments.Application.Errors;
using OnePlatform.Clearing.Payments.Application.Persistence;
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

  public ReceivePaymentHandler(
    IPaymentRepository payments,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider,
    IEnumerable<IPaymentCheck> checks
  )
  {
    _payments = payments;
    _unitOfWork = unitOfWork;
    _timeProvider = timeProvider;
    _checks = checks.ToArray();
  }

  public async Task<Result<PaymentId>> Handle(
    ReceivePaymentCommand command,
    CancellationToken ct = default
  )
  {
    var receivedAt = _timeProvider.GetUtcNow();

    // TODO: check debtor funds.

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
      receivedAt
    );

    if (result.IsFailure)
      return Result.Failure<PaymentId>(result.Error);

    var payment = result.Value;

    // Step 2: run every check and record its answer in the payment.
    var validation = await RunValidationsAsync(payment, ct);

    if (validation.IsFailure)
      return Result.Failure<PaymentId>(validation.Error);

    // Step 3: save once. The payment is now Validated or Rejected.
    await _payments.AddAsync(payment, ct);

    try
    {
      await _unitOfWork.SaveChangesAsync(ct);
    }
    catch (PersistenceConflictException ex)
      when (ex.ConstraintName ==
          PaymentPersistenceConstraints.UniquePayment)
    {
      return Result.Failure<PaymentId>(
          PaymentApplicationErrors.PaymentAlreadyExists
      );
    }

    // Success means "the payment was received and processed".
    // Whether it was accepted or rejected is in payment.Status.
    return Result.Success(payment.Id);
  }

  private async Task<Result> RunValidationsAsync(
    Payment payment,
    CancellationToken ct)
  {
    // One at a time on purpose: simple, and safe if the checks share a DbContext.
    foreach (var check in _checks)
    {
      var answer = await RunCheckSafelyAsync(check, payment, ct);

      if (answer.IsFailure)
        return Result.Failure(answer.Error);

      var recorded = payment.RecordValidationResult(
        check.Type,
        answer.Value,
        _timeProvider.GetUtcNow());

      if (recorded.IsFailure)
        return recorded;
    }

    // All answers are in: the payment decides Validated or Rejected.
    // If a check is missing (not registered), this returns ValidationIncomplete.
    return payment.CompleteValidation(_timeProvider.GetUtcNow());
  }

  // if a check throws something unexpected, convert it into a Result failure
  private async Task<Result<ValidationOutcome>> RunCheckSafelyAsync(
    IPaymentCheck check,
    Payment payment,
    CancellationToken ct)
  {
    try
    {
      var validationResult = await check.RunAsync(payment, ct);
      return Result.Success(validationResult);
    }
    catch (Exception ex) when (ex is not OperationCanceledException)
    {
      return Result.Failure<ValidationOutcome>(
        PaymentApplicationErrors.CheckUnavailable(check.Type));
    }
  }
}