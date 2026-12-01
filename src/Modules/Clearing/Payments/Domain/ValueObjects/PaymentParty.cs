using OnePlatform.Clearing.Institutions.Domain.ValueObjects;
using OnePlatform.Clearing.Shared.Domain.Exceptions;
using OnePlatform.Clearing.Shared.Domain.ValueObjects;

namespace OnePlatform.Clearing.Payments.Domain.ValueObjects;

public sealed record PaymentParty
{
  // don't confuse PartyAccountNumber with Account.AccountNumber.
  // the first is the institution customer's account number
  // the second one is a business identifier
  public PartyAccountNumber PartyAccountNumber { get; }
  public Name Name { get; }
  public InstitutionId InstitutionId { get; }

  private PaymentParty()
  {
    PartyAccountNumber = null!;
    Name = null!;
    InstitutionId = null!;
  }
  private PaymentParty(
    PartyAccountNumber accountNumber,
    Name name,
    InstitutionId institutionId)
  {
    PartyAccountNumber = accountNumber;
    Name = name;
    InstitutionId = institutionId;
  }

  public static Result<PaymentParty> Create(
    PartyAccountNumber accountNumber,
    Name name,
    InstitutionId institutionId
  )
  {
    if (accountNumber is null)
      return Result.Failure<PaymentParty>(PartyDetailsErrors.AccountRequired);

    if (name is null)
      return Result.Failure<PaymentParty>(PartyDetailsErrors.NameRequired);
    
    if (institutionId is null)
      return Result.Failure<PaymentParty>(PartyDetailsErrors.InstitutionIDRequired);

    return Result.Success(
      new PaymentParty(
        accountNumber,
        name,
        institutionId)
    );
  }
}

public static class PartyDetailsErrors
{
  public static readonly Error AccountRequired = new(
    "PaymentParty.AccountRequired", "Member account is required.");

  public static readonly Error NameRequired = new(
    "PaymentParty.NameRequired", "Member name is required.");

  public static readonly Error InstitutionIDRequired = new(
    "PaymentParty.InstitutionIDRequired", "InstitutionId is required.");
}