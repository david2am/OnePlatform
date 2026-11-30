using OnePlatform.Clearing.Payments.Domain.ValueObjects;
using Xunit;

namespace OnePlatform.Clearing.Payments.Domain.UnitTests.ValueObjects;

public class PaymentIdTests
{
    // ---------- Create ----------

    [Fact]
    public void Create_WhenGuidIsEmpty_ReturnsRequiredError()
    {
        var result = PaymentId.Create(Guid.Empty);

        Assert.True(result.IsFailure);
        Assert.Equal(PaymentIdErrors.Required, result.Error);
    }

    [Fact]
    public void Create_WhenGuidIsValid_ReturnsSuccessWithSameValue()
    {
        var guid = Guid.NewGuid();

        var result = PaymentId.Create(guid);

        Assert.True(result.IsSuccess);
        Assert.Equal(guid, result.Value.Value);
    }

    // ---------- FromGuid ----------

    [Fact]
    public void FromGuid_WhenGuidIsValid_WrapsSameValue()
    {
        var guid = Guid.NewGuid();

        var paymentId = PaymentId.FromGuid(guid);

        Assert.Equal(guid, paymentId.Value);
    }

    [Fact]
    public void FromGuid_WhenGuidIsEmpty_DoesNotValidateAndWrapsIt()
    {
        // FromGuid is the "trusted" path (e.g., rehydrating from the database).
        // Unlike Create, it intentionally does no validation.
        var paymentId = PaymentId.FromGuid(Guid.Empty);

        Assert.Equal(Guid.Empty, paymentId.Value);
    }

    // ---------- New ----------

    [Fact]
    public void New_ReturnsNonEmptyGuid()
    {
        var paymentId = PaymentId.New();

        Assert.NotEqual(Guid.Empty, paymentId.Value);
    }

    [Fact]
    public void New_ReturnsVersion7Guid()
    {
        var paymentId = PaymentId.New();

        Assert.Equal(7, paymentId.Value.Version);
    }

    [Fact]
    public void New_CalledTwice_ReturnsDifferentValues()
    {
        var first = PaymentId.New();
        var second = PaymentId.New();

        Assert.NotEqual(first, second);
    }

    [Fact]
    public void New_CalledManyTimes_ReturnsUniqueValues()
    {
        const int count = 1_000;

        var values = Enumerable.Range(0, count)
            .Select(_ => PaymentId.New().Value)
            .ToHashSet();

        Assert.Equal(count, values.Count);
    }

    [Fact]
    public void New_IdsGeneratedLaterSortAfterEarlierOnes()
    {
        // Version 7 GUIDs start with a timestamp, so a later one
        // compares greater than an earlier one (when the clock moves forward).
        var first = PaymentId.New();
        Thread.Sleep(5);
        var second = PaymentId.New();

        Assert.True(first.Value.CompareTo(second.Value) < 0);
    }

    // ---------- Equality ----------

    [Fact]
    public void TwoPaymentIds_WithSameGuid_AreEqual()
    {
        var guid = Guid.NewGuid();

        var first = PaymentId.FromGuid(guid);
        var second = PaymentId.Create(guid).Value;

        Assert.Equal(first, second);
        Assert.Equal(first.GetHashCode(), second.GetHashCode());
    }

    [Fact]
    public void TwoPaymentIds_WithDifferentGuids_AreNotEqual()
    {
        var first = PaymentId.FromGuid(Guid.NewGuid());
        var second = PaymentId.FromGuid(Guid.NewGuid());

        Assert.NotEqual(first, second);
    }
}

public class PaymentIdErrorsTests
{
    [Fact]
    public void Required_HasExpectedCodeAndMessage()
    {
        Assert.Equal("PaymentId.Required", PaymentIdErrors.Required.Code);
        Assert.Equal("PaymentId is required.", PaymentIdErrors.Required.Message);
    }
}