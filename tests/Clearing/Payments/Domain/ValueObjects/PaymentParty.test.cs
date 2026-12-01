using OnePlatform.Clearing.Institutions.Domain.ValueObjects;
using OnePlatform.Clearing.Payments.Domain.ValueObjects;
using OnePlatform.Clearing.Shared.Domain.Exceptions;
using OnePlatform.Clearing.Shared.Domain.ValueObjects;

namespace OnePlatform.Clearing.Payments.Domain.Tests.ValueObjects;

public sealed class PaymentPartyTests
{
    #region Create

    [Fact]
    public void Create_WithValidInput_ShouldSucceed()
    {
        // Arrange
        var accountNumber = CreateAccountNumber("123456789");
        var name = CreateName("John Doe");
        var institutionId = InstitutionId.New();

        // Act
        var result = PaymentParty.Create(
            accountNumber,
            name,
            institutionId
        );

        // Assert
        Assert.True(result.IsSuccess);

        Assert.Equal(accountNumber, result.Value.PartyAccountNumber);
        Assert.Equal(name, result.Value.Name);
        Assert.Equal(institutionId, result.Value.InstitutionId);
    }

    [Fact]
    public void Create_WithNullAccountNumber_ShouldFail()
    {
        // Arrange
        var name = CreateName("John Doe");
        var institutionId = InstitutionId.New();

        // Act
        var result = PaymentParty.Create(
            null!,
            name,
            institutionId
        );

        // Assert
        AssertFailure(result, PartyDetailsErrors.AccountRequired);
    }

    [Fact]
    public void Create_WithNullName_ShouldFail()
    {
        // Arrange
        var accountNumber = CreateAccountNumber("123456789");
        var institutionId = InstitutionId.New();

        // Act
        var result = PaymentParty.Create(
            accountNumber,
            null!,
            institutionId
        );

        // Assert
        AssertFailure(result, PartyDetailsErrors.NameRequired);
    }

    [Fact]
    public void Create_WithNullInstitutionId_ShouldFail()
    {
        // Arrange
        var accountNumber = CreateAccountNumber("123456789");
        var name = CreateName("John Doe");

        // Act
        var result = PaymentParty.Create(
            accountNumber,
            name,
            null!
        );

        // Assert
        AssertFailure(result, PartyDetailsErrors.InstitutionIDRequired);
    }

    #endregion

    #region Equality

    [Fact]
    public void Equals_WithSameValues_ShouldReturnTrue()
    {
        // Arrange
        var accountNumber = CreateAccountNumber("123456789");
        var name = CreateName("John Doe");
        var institutionId = InstitutionId.New();

        var first = CreatePaymentParty(
            accountNumber,
            name,
            institutionId
        );

        var second = CreatePaymentParty(
            accountNumber,
            name,
            institutionId
        );

        // Act & Assert
        Assert.Equal(first, second);
    }

    [Fact]
    public void Equals_WithDifferentAccountNumbers_ShouldReturnFalse()
    {
        // Arrange
        var name = CreateName("John Doe");
        var institutionId = InstitutionId.New();

        var first = CreatePaymentParty(
            CreateAccountNumber("123456789"),
            name,
            institutionId
        );

        var second = CreatePaymentParty(
            CreateAccountNumber("987654321"),
            name,
            institutionId
        );

        // Act & Assert
        Assert.NotEqual(first, second);
    }

    [Fact]
    public void Equals_WithDifferentNames_ShouldReturnFalse()
    {
        // Arrange
        var accountNumber = CreateAccountNumber("123456789");
        var institutionId = InstitutionId.New();

        var first = CreatePaymentParty(
            accountNumber,
            CreateName("John Doe"),
            institutionId
        );

        var second = CreatePaymentParty(
            accountNumber,
            CreateName("Jane Doe"),
            institutionId
        );

        // Act & Assert
        Assert.NotEqual(first, second);
    }

    [Fact]
    public void Equals_WithDifferentInstitutions_ShouldReturnFalse()
    {
        // Arrange
        var accountNumber = CreateAccountNumber("123456789");
        var name = CreateName("John Doe");

        var first = CreatePaymentParty(
            accountNumber,
            name,
            InstitutionId.New()
        );

        var second = CreatePaymentParty(
            accountNumber,
            name,
            InstitutionId.New()
        );

        // Act & Assert
        Assert.NotEqual(first, second);
    }

    #endregion

    #region Helpers

    private static PaymentParty CreatePaymentParty(
        PartyAccountNumber accountNumber,
        Name name,
        InstitutionId institutionId)
    {
        var result = PaymentParty.Create(
            accountNumber,
            name,
            institutionId
        );

        Assert.True(
            result.IsSuccess,
            $"Expected PaymentParty creation to succeed, but it failed with: {result.Error}"
        );

        return result.Value;
    }

    private static PartyAccountNumber CreateAccountNumber(string value)
    {
        var result = PartyAccountNumber.Create(value);

        Assert.True(
            result.IsSuccess,
            $"Expected account number creation to succeed, but it failed with: {result.Error}"
        );

        return result.Value;
    }

    private static Name CreateName(string value)
    {
        var result = Name.Create(value);

        Assert.True(
            result.IsSuccess,
            $"Expected name creation to succeed, but it failed with: {result.Error}"
        );

        return result.Value;
    }

    private static void AssertFailure(
        Result<PaymentParty> result,
        Error expectedError)
    {
        Assert.True(
            result.IsFailure,
            "Expected PaymentParty creation to fail, but it succeeded."
        );

        Assert.Equal(expectedError, result.Error);
    }

    #endregion
}