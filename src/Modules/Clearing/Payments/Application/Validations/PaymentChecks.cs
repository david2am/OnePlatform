using OnePlatform.Clearing.Payments.Application.Abstractions;
using OnePlatform.Clearing.Payments.Domain.Entities;
using OnePlatform.Clearing.Payments.Domain.Enums;

namespace OnePlatform.Clearing.Payments.Application.Validations;

// One validation done on a payment. Each implementation owns ONE check type
// and only answers: did it pass or fail?
public interface IPaymentCheck
{
  ValidationCheck Type { get; }

  Task<ValidationOutcome> RunAsync(Payment payment, CancellationToken ct);
}

// ---------------------------------------------------------------------------
// Duplicate
// ---------------------------------------------------------------------------
public sealed class DuplicateCheck : IPaymentCheck
{
  private readonly IPaymentRepository _payments;

  public DuplicateCheck(IPaymentRepository payments) => _payments = payments;

  public ValidationCheck Type => ValidationCheck.Duplicate;

  public async Task<ValidationOutcome> RunAsync(
    Payment payment,
    CancellationToken ct)
  {
    var alreadyExists = await _payments.ExistsAsync(
      payment.SenderInstitutionId,
      payment.MessageId,
      ct);

    return alreadyExists
      ? ValidationOutcome.Fail
      : ValidationOutcome.Pass;
  }
}

// ---------------------------------------------------------------------------
// Membership
// ---------------------------------------------------------------------------
public sealed class MembershipCheck : IPaymentCheck
{
  private readonly IInstitutionMembershipProvider _adapter;

  public MembershipCheck(
    IInstitutionMembershipProvider adapter
  ) =>  _adapter = adapter;

  public ValidationCheck Type => ValidationCheck.Membership;

  public async Task<ValidationOutcome> RunAsync(
    Payment payment,
    CancellationToken ct)
  {
    // Every institution in the payment chain must be an active member.
    foreach (var agent in payment.Agents)
    {
      var isActive = await _adapter.IsActiveMemberAsync(
        agent.InstitutionId,
        ct);

      if (!isActive)
        return ValidationOutcome.Fail;
    }

    return ValidationOutcome.Pass;
  }
}
// ---------------------------------------------------------------------------
// Validate that Account Exists & is Active
// ---------------------------------------------------------------------------

public sealed class AccountCheck : IPaymentCheck
{
    private readonly IAccountEligibilityProvider _adapter;

    public AccountCheck(
      IAccountEligibilityProvider adapter
    ) =>  _adapter = adapter;

    public ValidationCheck Type => ValidationCheck.Account;

    public async Task<ValidationOutcome> RunAsync(
        Payment payment,
        CancellationToken ct)
    {
        var currency = payment.Amount.Currency;

        foreach (var agent in payment.Agents)
        {
            var isEligible = await _adapter.IsEligibleAsync(
              agent.InstitutionId,
              currency,
              ct
            );

            if (!isEligible)
                return ValidationOutcome.Fail;
        }

        return ValidationOutcome.Pass;
    }
}