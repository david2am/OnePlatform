using MessageIdVo = OnePlatform.Clearing.Payments.Domain.ValueObjects.MessageId;
using EndToEndIdVo = OnePlatform.Clearing.Payments.Domain.ValueObjects.EndToEndId;
using CurrencyVo = OnePlatform.Clearing.Shared.Domain.ValueObjects.Currency;
using OnePlatform.Clearing.Shared.Domain.Exceptions;
using OnePlatform.Clearing.Payments.Application.Commands;
using OnePlatform.Clearing.Payments.Domain.ValueObjects;
using OnePlatform.Clearing.Institutions.Domain.ValueObjects;
using OnePlatform.Clearing.Shared.Domain.ValueObjects;
using OnePlatform.Clearing.Payments.Domain.Entities;

namespace OnePlatform.Api.Payments;

public sealed record ReceivePaymentRequest(
    string MessageId,
    string EndToEndId,
    long Amount,
    string Currency,

    Guid SenderInstitutionId,

    // Debtor
    string DebtorAccountNumber,
    string DebtorName,
    Guid DebtorInstitutionId,

    // Creditor
    string CreditorAccountNumber,
    string CreditorName,
    Guid CreditorInstitutionId,

    // Institutional participants
    IReadOnlyCollection<PaymentAgentRequest> Agents,
    string InitiatedAt
)
{
    private Result<IReadOnlyCollection<PaymentAgent>> CreateAgents()
    {
        if (Agents is null)
            return Result.Failure<IReadOnlyCollection<PaymentAgent>>(
                PaymentRequestErrors.PaymentAgentRequired);

        var agents = new List<PaymentAgent>();

        foreach (var agent in Agents)
        {
            if (agent is null)
                return Result.Failure<IReadOnlyCollection<PaymentAgent>>(
                    PaymentRequestErrors.InvalidPaymentAgent);

            var institutionIdResult = InstitutionId.Create(agent.InstitutionId);

            if (institutionIdResult.IsFailure)
                return Result.Failure<IReadOnlyCollection<PaymentAgent>>(
                    institutionIdResult.Error);

            if (!Enum.IsDefined(agent.Role))
                return Result.Failure<IReadOnlyCollection<PaymentAgent>>(
                    PaymentRequestErrors.InvalidPaymentAgentRole);

            var paymentAgentResult = PaymentAgent.Create(
                institutionIdResult.Value,
                agent.Role);

            if (paymentAgentResult.IsFailure)
                return Result.Failure<IReadOnlyCollection<PaymentAgent>>(
                    paymentAgentResult.Error);

            agents.Add(paymentAgentResult.Value);
        }

        IReadOnlyCollection<PaymentAgent> result = agents.AsReadOnly();

        return Result.Success(result);
    }
    public Result<ReceivePaymentCommand> ToCommand()
    {
        var msgIdResult = MessageIdVo.Create(MessageId);

        if (msgIdResult.IsFailure)
            return Result.Failure<ReceivePaymentCommand>(
                msgIdResult.Error);

        var e2eIdResult = EndToEndIdVo.Create(EndToEndId);

        if (e2eIdResult.IsFailure)
            return Result.Failure<ReceivePaymentCommand>(
                e2eIdResult.Error);

        var currencyResult = CurrencyVo.Create(Currency);
        if (currencyResult.IsFailure)
            return Result.Failure<ReceivePaymentCommand>(
                currencyResult.Error);

        var amountResult = Money.Create(Amount, currencyResult.Value);

        if (amountResult.IsFailure)
            return Result.Failure<ReceivePaymentCommand>(
                amountResult.Error);

        var senderInstitutionIdResult = InstitutionId.Create(SenderInstitutionId);

        if (senderInstitutionIdResult.IsFailure)
            return Result.Failure<ReceivePaymentCommand>(
                senderInstitutionIdResult.Error
            );
        
        var debtorAccountNumberResult = AccountNumber.Create(DebtorAccountNumber);
        if (debtorAccountNumberResult.IsFailure)
            return Result.Failure<ReceivePaymentCommand>(
                debtorAccountNumberResult.Error
            );
        
        var debtorNameResult = Name.Create(DebtorName);
        if (debtorNameResult.IsFailure)
            return Result.Failure<ReceivePaymentCommand>(
                debtorNameResult.Error
            );
        
        var DebtorInstitutionIdResult = InstitutionId.Create(DebtorInstitutionId);
        if (DebtorInstitutionIdResult.IsFailure)
            return Result.Failure<ReceivePaymentCommand>(
                DebtorInstitutionIdResult.Error
            );

        var debtorResult = PaymentParty.Create(
            debtorAccountNumberResult.Value,
            debtorNameResult.Value,
            DebtorInstitutionIdResult.Value
        );

        if (debtorResult.IsFailure)
            return Result.Failure<ReceivePaymentCommand>(
                debtorResult.Error);

        var creditorAccountNumberResult = AccountNumber.Create(CreditorAccountNumber);
        if (creditorAccountNumberResult.IsFailure)
            return Result.Failure<ReceivePaymentCommand>(
                creditorAccountNumberResult.Error
            );
        
        var creditorNameResult = Name.Create(CreditorName);
        if (creditorNameResult.IsFailure)
            return Result.Failure<ReceivePaymentCommand>(
                creditorNameResult.Error
            );

        var CreditorInstitutionIdResult = InstitutionId.Create(CreditorInstitutionId);
        if (CreditorInstitutionIdResult.IsFailure)
            return Result.Failure<ReceivePaymentCommand>(
                CreditorInstitutionIdResult.Error
            );

        var creditorResult = PaymentParty.Create(
            creditorAccountNumberResult.Value,
            creditorNameResult.Value,
            CreditorInstitutionIdResult.Value
        );

        if (creditorResult.IsFailure)
            return Result.Failure<ReceivePaymentCommand>(
                creditorResult.Error);

        if (Agents is null)
            return Result.Failure<ReceivePaymentCommand>(
                PaymentRequestErrors.PaymentAgentRequired);

        var agentsResult = CreateAgents();

        if (agentsResult.IsFailure)
            return Result.Failure<ReceivePaymentCommand>(
                agentsResult.Error);

        // validates datetime format
        var initiatedAtResult = Timestamp.Create(
            InitiatedAt,
            nameof(InitiatedAt));

        if (initiatedAtResult.IsFailure)
            return Result.Failure<ReceivePaymentCommand>(
                initiatedAtResult.Error);

        var command = new ReceivePaymentCommand(
            msgIdResult.Value,
            e2eIdResult.Value,
            amountResult.Value,
            senderInstitutionIdResult.Value,
            debtorResult.Value,
            creditorResult.Value,
            agentsResult.Value,
            initiatedAtResult.Value
        );

        return Result.Success(command);
    }
}

public static class PaymentRequestErrors
{
    public static readonly Error PaymentAgentRequired = new(
        "PaymentRequest.PaymentAgentRequired",
        "PaymentAgents are required."
    );

    public static readonly Error InvalidPaymentAgent = new(
        "PaymentRequest.InvalidPaymentAgent",
        "A agent cannot be null."
    );

    public static readonly Error InvalidPaymentAgentRole = new(
        "PaymentRequest.InvalidPaymentAgentRole",
        "The agent role is invalid."
    );
}
