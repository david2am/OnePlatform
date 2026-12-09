using OnePlatform.Clearing.Accounts.Application;
using OnePlatform.Clearing.Accounts.Domain.Enums;
using OnePlatform.Clearing.Institutions.Application;
using OnePlatform.Clearing.Payments.Domain.Entities;
using OnePlatform.Clearing.Payments.Domain.Enums;

namespace OnePlatform.Clearing.Payments.Application.Validation;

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
  private readonly IInstitutionRepository _institutions;

  public MembershipCheck(IInstitutionRepository institutions) =>
    _institutions = institutions;

  public ValidationCheck Type => ValidationCheck.Membership;

  public async Task<ValidationOutcome> RunAsync(
    Payment payment,
    CancellationToken ct)
  {
    // Every institution in the payment chain must be an active member.
    foreach (var agent in payment.Agents)
    {
      var isActive = await _institutions.IsActiveMemberAsync(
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
    private readonly IAccountRepository _accounts;

    public AccountCheck(IAccountRepository accounts) =>
        _accounts = accounts;

    public ValidationCheck Type => ValidationCheck.Account;

    public async Task<ValidationOutcome> RunAsync(
        Payment payment,
        CancellationToken ct)
    {
        var currency = payment.Amount.Currency;

        foreach (var agent in payment.Agents)
        {
            var status = await _accounts.GetStatusAsync(
                agent.InstitutionId,
                currency,
                ct);

            // null means it doesn't exist
            if (status is null || status != AccountStatus.Active)
                return ValidationOutcome.Fail;
        }

        return ValidationOutcome.Pass;
    }
}