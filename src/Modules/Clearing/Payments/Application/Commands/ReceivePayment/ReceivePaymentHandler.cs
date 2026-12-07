
using OnePlatform.Clearing.Payments.Application.Errors;
using OnePlatform.Clearing.Payments.Application.Persistence;
using OnePlatform.Clearing.Payments.Domain.Entities;
using OnePlatform.Clearing.Shared.Application.Abstractions;
using OnePlatform.Clearing.Shared.Application.Exceptions;
using OnePlatform.Clearing.Shared.Domain.Exceptions;

namespace OnePlatform.Clearing.Payments.Application.Commands;

public sealed class ReceivePaymentHandler : ICommandHandler<ReceivePaymentCommand, Payment>
{
  private readonly IPaymentRepository _payments;
  private readonly IUnitOfWork _unitOfWork;
  private readonly TimeProvider _timeProvider;

  public ReceivePaymentHandler(
    IPaymentRepository payments,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider
  )
  {
    _payments = payments;
    _unitOfWork = unitOfWork;
    _timeProvider = timeProvider;
  }

  public async Task<Result<Payment>> Handle(
    ReceivePaymentCommand command,
    CancellationToken ct = default
  )
  {
    var receivedAt = _timeProvider.GetUtcNow();
    // validate the account status
    // validate that the senderInstitution is the account's associated institution
    // validate that the debtor has money
    // remove initiatedAt
    // var 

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
      return Result.Failure<Payment>(result.Error);

    var payment = result.Value;

    try
    {
      await _payments.AddAsync(payment, ct);
      await _unitOfWork.SaveChangesAsync(ct);
    }
    catch (PersistenceConflictException ex)
      when (ex.ConstraintName ==
          PaymentPersistenceConstraints.UniquePayment)
    {
      return Result.Failure<Payment>(
          PaymentApplicationErrors.PaymentAlreadyExists
      );
    }

    return Result.Success(payment);
  }
}