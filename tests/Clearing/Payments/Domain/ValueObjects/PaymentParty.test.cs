using OnePlatform.Clearing.Payments.Domain.ValueObjects;
using OnePlatform.Clearing.Shared.Domain.ValueObjects;
using Xunit;

namespace OnePlatform.Clearing.Payments.Domain.UnitTests.ValueObjects;

public class PaymentPartyTests
{
    // ---------- Helpers: the ONLY place to adjust if your types differ ----------

    private static PartyAccountNumber ValidAccountNumber() =>
        PartyAccountNumber.Create("12345678").Value;

    private static Name ValidName() =>
        Name.Create("Jane Doe").Value;

    // ---------- Happy path ----------

    [Fact]
    public void Create_WhenAllValuesAreValid_ReturnsSuccess()
    {
        var accountNumber = ValidAccountNumber();
        var name = ValidName();
        var institutionId = Guid.NewGuid();

        var result = PaymentParty.Create(accountNumber, name, institutionId);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void Create_WhenAllValuesAreValid_PreservesEveryValue()
    {
        var accountNumber = ValidAccountNumber();
        var name = ValidName();
        var institutionId = Guid.NewGuid();

        var party = PaymentParty.Create(accountNumber, name, institutionId).Value;

        Assert.Equal(accountNumber, party.PartyAccountNumber);
        Assert.Equal(name, party.Name);
        Assert.Equal(institutionId, party.InstitutionId);
    }

    // ---------- One invalid input at a time ----------

    [Fact]
    public void Create_WhenAccountNumberIsNull_ReturnsAccountRequiredError()
    {
        var result = PaymentParty.Create(null!, ValidName(), Guid.NewGuid());

        Assert.True(result.IsFailure);
        Assert.Equal(PartyDetailsErrors.AccountRequired, result.Error);
    }

    [Fact]
    public void Create_WhenNameIsNull_ReturnsNameRequiredError()
    {
        var result = PaymentParty.Create(ValidAccountNumber(), null!, Guid.NewGuid());

        Assert.True(result.IsFailure);
        Assert.Equal(PartyDetailsErrors.NameRequired, result.Error);
    }

    [Fact]
    public void Create_WhenInstitutionIdIsEmpty_ReturnsInstitutionIdRequiredError()
    {
        var result = PaymentParty.Create(ValidAccountNumber(), ValidName(), Guid.Empty);

        Assert.True(result.IsFailure);
        Assert.Equal(PartyDetailsErrors.InstitutionIDRequired, result.Error);
    }

    // ---------- Validation order (several invalid inputs at once) ----------

    [Fact]
    public void Create_WhenEverythingIsInvalid_ReturnsAccountRequiredFirst()
    {
        var result = PaymentParty.Create(null!, null!, Guid.Empty);

        Assert.True(result.IsFailure);
        Assert.Equal(PartyDetailsErrors.AccountRequired, result.Error);
    }

    [Fact]
    public void Create_WhenNameAndInstitutionAreInvalid_ReturnsNameRequiredFirst()
    {
        var result = PaymentParty.Create(ValidAccountNumber(), null!, Guid.Empty);

        Assert.True(result.IsFailure);
        Assert.Equal(PartyDetailsErrors.NameRequired, result.Error);
    }

    // ---------- Equality ----------

    [Fact]
    public void TwoParties_WithSameValues_AreEqual()
    {
        var accountNumber = ValidAccountNumber();
        var name = ValidName();
        var institutionId = Guid.NewGuid();

        var first = PaymentParty.Create(accountNumber, name, institutionId).Value;
        var second = PaymentParty.Create(accountNumber, name, institutionId).Value;

        Assert.Equal(first, second);
        Assert.Equal(first.GetHashCode(), second.GetHashCode());
    }

    [Fact]
    public void TwoParties_WithDifferentInstitutionIds_AreNotEqual()
    {
        var accountNumber = ValidAccountNumber();
        var name = ValidName();

        var first = PaymentParty.Create(accountNumber, name, Guid.NewGuid()).Value;
        var second = PaymentParty.Create(accountNumber, name, Guid.NewGuid()).Value;

        Assert.NotEqual(first, second);
    }
}

public class PartyDetailsErrorsTests
{
    [Fact]
    public void AccountRequired_HasExpectedCodeAndMessage()
    {
        Assert.Equal("PaymentParty.AccountRequired", PartyDetailsErrors.AccountRequired.Code);
        Assert.Equal("Member account is required.", PartyDetailsErrors.AccountRequired.Message);
    }

    [Fact]
    public void NameRequired_HasExpectedCodeAndMessage()
    {
        Assert.Equal("PaymentParty.NameRequired", PartyDetailsErrors.NameRequired.Code);
        Assert.Equal("Member name is required.", PartyDetailsErrors.NameRequired.Message);
    }

    [Fact]
    public void InstitutionIdRequired_HasExpectedCodeAndMessage()
    {
        Assert.Equal("PaymentParty.InstitutionIDRequired", PartyDetailsErrors.InstitutionIDRequired.Code);
        Assert.Equal("InstitutionId is required.", PartyDetailsErrors.InstitutionIDRequired.Message);
    }
}