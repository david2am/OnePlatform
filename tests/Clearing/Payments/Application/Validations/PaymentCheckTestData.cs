
using OnePlatform.Clearing.Institutions.Domain.ValueObjects;
using OnePlatform.Clearing.Payments.Domain.Entities;
using OnePlatform.Clearing.Payments.Domain.Enums;
using OnePlatform.Clearing.Payments.Domain.ValueObjects;
using OnePlatform.Clearing.Shared.Domain.ValueObjects;

namespace OnePlatform.Clearing.Tests.Payments.Application.Validations;

public static class PaymentCheckTestData
{
    public static Payment CreatePayment()
    {
        // Institutions
        var debtorInstitutionId =
            InstitutionId.FromGuid(Guid.NewGuid());

        var creditorInstitutionId =
            InstitutionId.FromGuid(Guid.NewGuid());

        // Payment parties
        var debtor = PaymentParty.Create(
            AccountNumber.Create("DEBTOR-001").Value,
            Name.Create("Debtor Customer").Value,
            debtorInstitutionId
        ).Value;

        var creditor = PaymentParty.Create(
            AccountNumber.Create("CREDITOR-001").Value,
            Name.Create("Creditor Customer").Value,
            creditorInstitutionId
        ).Value;

        // Payment agents
        var agents = new[]
        {
            PaymentAgent.Create(
                debtorInstitutionId,
                PaymentAgentRole.DebtorAgent
            ).Value,

            PaymentAgent.Create(
                creditorInstitutionId,
                PaymentAgentRole.CreditorAgent
            ).Value
        };

        // Payment identifiers
        var messageId = MessageId.Create("MSG-001").Value;
        var endToEndId = EndToEndId.Create("E2E-001").Value;

        // Payment amount
        var currency = Currency.Create("USD").Value;
        var amount = Money.Create(10_000, currency).Value;

        // Timestamps
        var receivedAt = DateTimeOffset.UtcNow;
        var initiatedAt = receivedAt.AddMinutes(-5);

        // Payment aggregate
        var result = Payment.Receive(
            messageId,
            endToEndId,
            amount,
            debtorInstitutionId,
            debtor,
            creditor,
            agents,
            initiatedAt,
            receivedAt
        );

        Assert.True(result.IsSuccess);

        return result.Value;
    }
}
