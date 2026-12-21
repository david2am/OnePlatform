using OnePlatform.Clearing.Payments.Application.Abstractions;
using OnePlatform.Clearing.Payments.Domain.Entities;
using OnePlatform.Clearing.Payments.Domain.Enums;

namespace OnePlatform.Clearing.Payments.Application.Validations;

// Each implementation owns ONE check type and only answers: pass or fail?
public interface IPaymentCheck
{
  ValidationCheck Type { get; }

  Task<ValidationOutcome> RunAsync(Payment payment, CancellationToken ct);
}

public sealed class PaymentCheckUnavailableException : Exception
{
  public PaymentCheckUnavailableException(
    ValidationCheck check,
    Exception? innerException = null)
    : base($"Payment check '{check}' is unavailable.", innerException)
  {
    Check = check;
  }

  public ValidationCheck Check { get; }
}

internal static class CheckHelpers
{
  // Passes only if every item is valid. Stops at the first invalid one.
  // An empty list passes, so Payment.Receive must require agents.
  public static async Task<ValidationOutcome> AllAsync<T>(
    IEnumerable<T> items,
    Func<T, Task<bool>> isValid)
  {
    foreach (var item in items)
    {
      if (!await isValid(item))
        return ValidationOutcome.Fail;
    }

    return ValidationOutcome.Pass;
  }
}

public sealed class DuplicateCheck : IPaymentCheck
{
  private readonly IPaymentRepository _payments;

  public DuplicateCheck(IPaymentRepository payments) => _payments = payments;

  public ValidationCheck Type => ValidationCheck.Duplicate;

  public async Task<ValidationOutcome> RunAsync(Payment payment, CancellationToken ct)
  {
    var alreadyExists = await _payments.ExistsAsync(
      payment.SenderInstitutionId,
      payment.MessageId,
      ct);

    return alreadyExists ? ValidationOutcome.Fail : ValidationOutcome.Pass;
  }
}

// Every institution in the payment chain must be an active member.
public sealed class MembershipCheck : IPaymentCheck
{
  private readonly IInstitutionMembershipProvider _adapter;

  public MembershipCheck(IInstitutionMembershipProvider adapter) => _adapter = adapter;

  public ValidationCheck Type => ValidationCheck.Membership;

  public Task<ValidationOutcome> RunAsync(Payment payment, CancellationToken ct) =>
    CheckHelpers.AllAsync(
      payment.Agents.Select(a => a.InstitutionId).Distinct(),
      id => _adapter.IsActiveMemberAsync(id, ct));
}

// Every institution must have an eligible account in the payment currency.
public sealed class AccountCheck : IPaymentCheck
{
  private readonly IAccountEligibilityProvider _adapter;

  public AccountCheck(IAccountEligibilityProvider adapter) => _adapter = adapter;

  public ValidationCheck Type => ValidationCheck.Account;

  public Task<ValidationOutcome> RunAsync(Payment payment, CancellationToken ct) =>
    CheckHelpers.AllAsync(
      payment.Agents.Select(a => a.InstitutionId).Distinct(),
      id => _adapter.IsEligibleAsync(id, payment.Amount.Currency, ct));
}