using OnePlatform.Clearing.Institutions.Domain.ValueObjects;
using OnePlatform.Clearing.Shared.Domain.Results;
using OnePlatform.Clearing.Shared.Domain.ValueObjects;

namespace OnePlatform.Clearing.Payments.Domain.ValueObjects;

public sealed record PaymentParty
{
  // this is the institution's customer account number
  public AccountNumber AccountNumber { get; }
  public Name Name { get; }
  public InstitutionId InstitutionId { get; }

  private PaymentParty()
  {
    AccountNumber = null!;
    Name = null!;
    InstitutionId = null!;
  }
  private PaymentParty(
    AccountNumber accountNumber,
    Name name,
    InstitutionId institutionId)
  {
    AccountNumber = accountNumber;
    Name = name;
    InstitutionId = institutionId;
  }

  public static Result<PaymentParty> Create(
    AccountNumber accountNumber,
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
    "PaymentParty.AccountRequired",
    "Member account is required.",
    ErrorType.Validation);

  public static readonly Error NameRequired = new(
    "PaymentParty.NameRequired",
    "Member name is required.",
    ErrorType.Validation);

  public static readonly Error InstitutionIDRequired = new(
    "PaymentParty.InstitutionIDRequired",
    "InstitutionId is required.",
    ErrorType.Validation);
}