using MessageIdVo = OnePlatform.Clearing.Payments.Domain.ValueObjects.MessageId;
using EndToEndIdVo = OnePlatform.Clearing.Payments.Domain.ValueObjects.EndToEndId;
using CurrencyVo = OnePlatform.Clearing.Shared.Domain.ValueObjects.Currency;
using OnePlatform.Clearing.Shared.Domain.Exceptions;
using OnePlatform.Clearing.Payments.Application.Commands;
using OnePlatform.Clearing.Payments.Domain.ValueObjects;
using OnePlatform.Clearing.Institutions.Domain.ValueObjects;
using OnePlatform.Clearing.Accounts.Domain.ValueObjects;
using OnePlatform.Clearing.Shared.Domain.ValueObjects;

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
    IReadOnlyCollection<ParticipantRequest> Participants,

    DateTimeOffset InitiatedAt
)
{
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
        
        var debtorAccountNumberResult = PartyAccountNumber.Create(DebtorAccountNumber);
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

        var creditorAccountNumberResult = PartyAccountNumber.Create(CreditorAccountNumber);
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

        if (Participants is null)
            return Result.Failure<ReceivePaymentCommand>(
                PaymentRequestErrors.ParticipantsRequired);

        var participantInputs = new List<ParticipantInput>();

        foreach (var participant in Participants)
        {
            var institutionIdResult = InstitutionId.Create(participant.InstitutionId);

            if (institutionIdResult.IsFailure)
                return Result.Failure<ReceivePaymentCommand>(
                    institutionIdResult.Error);

            var accountIdResult = AccountId.Create(participant.AccountId);

            if (accountIdResult.IsFailure)
                return Result.Failure<ReceivePaymentCommand>(
                    accountIdResult.Error);

            if (!Enum.IsDefined(participant.Role))
                return Result.Failure<ReceivePaymentCommand>(
                    PaymentRequestErrors.InvalidParticipantRole);

            participantInputs.Add(
                new ParticipantInput(
                    institutionIdResult.Value,
                    accountIdResult.Value,
                    participant.Role
                )
            );
        }

        var command = new ReceivePaymentCommand(
            msgIdResult.Value,
            e2eIdResult.Value,
            amountResult.Value,
            senderInstitutionIdResult.Value,
            debtorResult.Value,
            creditorResult.Value,
            participantInputs,
            InitiatedAt
        );

        return Result.Success(command);
    }
}

public static class PaymentRequestErrors
{
    public static readonly Error ParticipantsRequired = new(
        "PaymentRequest.ParticipantsRequired",
        "Participants are required."
    );

    public static readonly Error InvalidParticipant = new(
        "PaymentRequest.InvalidParticipant",
        "A participant cannot be null."
    );

    public static readonly Error InvalidParticipantRole = new(
        "PaymentRequest.InvalidParticipantRole",
        "The participant role is invalid."
    );
}
