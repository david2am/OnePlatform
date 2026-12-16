using OnePlatform.Clearing.Payments.Domain.Entities;
using OnePlatform.Clearing.Payments.Domain.ValueObjects;
using OnePlatform.Clearing.Institutions.Domain.ValueObjects;
using OnePlatform.Clearing.Shared.Domain.ValueObjects;
using OnePlatform.Clearing.Payments.Domain.Enums;

namespace OnePlatform.Clearing.Payments.Application.Tests.Validation;

internal static class PaymentCheckTestData
{
    public static Payment CreatePayment()
    {
        var currency = Currency.Create("USD").Value;
        var amount = Money.Create(10_000, currency).Value;

        var senderInstitutionId = InstitutionId.New();
        var debtorInstitutionId = InstitutionId.New();
        var creditorInstitutionId = InstitutionId.New();

        var debtorAccount = AccountNumber.Create("DEBTOR-001").Value;
        var creditorAccount = AccountNumber.Create("CREDITOR-001").Value;

        var debtorName = Name.Create("Debtor").Value;
        var creditorName = Name.Create("Creditor").Value;

        var debtor = PaymentParty.Create(
            debtorAccount,
            debtorName,
            debtorInstitutionId
        ).Value;

        var creditor = PaymentParty.Create(
            creditorAccount,
            creditorName,
            creditorInstitutionId
        ).Value;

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

        var messageId = MessageId.Create("MSG-TEST-001").Value;
        var endToEndId = EndToEndId.Create("E2E-TEST-001").Value;

        var result = Payment.Receive(
            messageId,
            endToEndId,
            amount,
            senderInstitutionId,
            debtor,
            creditor,
            agents,
            DateTimeOffset.UtcNow.AddMinutes(-5),
            DateTimeOffset.UtcNow
        );

        return result.Value;
    }
}