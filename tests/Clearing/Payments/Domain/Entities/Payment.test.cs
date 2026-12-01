using OnePlatform.Clearing.Accounts.Domain.ValueObjects;
using OnePlatform.Clearing.Institutions.Domain.ValueObjects;
using OnePlatform.Clearing.Payments.Domain.DomainEvents;
using OnePlatform.Clearing.Payments.Domain.Entities;
using OnePlatform.Clearing.Payments.Domain.Enums;
using OnePlatform.Clearing.Payments.Domain.ValueObjects;
using OnePlatform.Clearing.Shared.Domain.ValueObjects;

namespace OnePlatform.Clearing.Payments.Domain.Tests;

public sealed class PaymentTests
{
  private static readonly DateTimeOffset BaseReceivedAt =
    new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

  private static readonly DateTimeOffset BaseInitiatedAt =
    BaseReceivedAt.AddMinutes(-5);

  #region Receive - Required Arguments & Parties

  [Fact]
  public void Receive_WhenValid_CreatesPendingPaymentWithEvents()
  {
    var messageId = CreateMessageId();
    var endToEndId = CreateEndToEndId();
    var amount = CreateMoney(15_000L);
    var debtorInstitution = CreateInstitutionId();
    var creditorInstitution = CreateInstitutionId();
    var debtor = CreateParty(debtorInstitution, "ACC-DEBTOR", "Debtor Corp");
    var creditor = CreateParty(creditorInstitution, "ACC-CREDITOR", "Creditor Corp");
    var participants = CreateDefaultParticipants(debtor, creditor);

    var result = Payment.Receive(
      messageId,
      endToEndId,
      amount,
      debtorInstitution,
      debtor,
      creditor,
      participants,
      BaseInitiatedAt,
      BaseReceivedAt);

    Assert.True(result.IsSuccess);

    var payment = result.Value;
    Assert.NotNull(payment.Id);
    Assert.Equal(messageId, payment.MessageId);
    Assert.Equal(endToEndId, payment.EndToEndId);
    Assert.Null(payment.ReturnOf);
    Assert.Equal(amount, payment.Amount);
    Assert.Equal(debtorInstitution, payment.SenderInstitutionId);
    Assert.Equal(debtor, payment.Debtor);
    Assert.Equal(creditor, payment.Creditor);
    Assert.Equal(PaymentType.CreditTransfer, payment.PaymentType);
    Assert.Equal(PaymentStatus.Pending, payment.Status);
    Assert.Equal(BaseInitiatedAt, payment.InitiatedAt);
    Assert.Equal(2, payment.Participants.Count);
    Assert.Empty(payment.ValidationResults);

    var receivedEvent = Assert.Single(
      payment.StatusEvents,
      e => e.EventType == PaymentEventType.Received);
    Assert.Equal(payment.Id, receivedEvent.PaymentId);
    Assert.Equal(BaseReceivedAt, receivedEvent.OccurredAt);

    var domainEvent = Assert.Single(payment.GetDomainEvents());
    var receivedDomainEvent = Assert.IsType<PaymentReceivedDomainEvent>(domainEvent);
    Assert.Equal(payment.Id, receivedDomainEvent.PaymentId);
    Assert.Equal(PaymentEventType.Received, receivedDomainEvent.EventType);
    Assert.Equal(BaseReceivedAt, receivedDomainEvent.OccurredAt);
  }

  [Fact]
  public void Receive_WhenSenderInstitutionDiffersFromDebtorAndCreditor_Succeeds()
  {
    var debtor = CreateParty(CreateInstitutionId(), "ACC-1", "Debtor");
    var creditor = CreateParty(CreateInstitutionId(), "ACC-2", "Creditor");
    var thirdPartySender = CreateInstitutionId();

    var result = Payment.Receive(
      CreateMessageId(),
      CreateEndToEndId(),
      CreateMoney(10_000L),
      thirdPartySender,
      debtor,
      creditor,
      CreateDefaultParticipants(debtor, creditor),
      BaseInitiatedAt,
      BaseReceivedAt);

    Assert.True(result.IsSuccess);
    Assert.Equal(thirdPartySender, result.Value.SenderInstitutionId);
  }

  [Fact]
  public void Receive_WhenMessageIdIsNull_FailsWithMessageIdRequired()
  {
    var (debtor, creditor, participants) = CreateValidPartiesAndParticipants();

    var result = Payment.Receive(
      null!,
      CreateEndToEndId(),
      CreateMoney(10_000L),
      debtor.InstitutionId,
      debtor,
      creditor,
      participants,
      BaseInitiatedAt,
      BaseReceivedAt);

    Assert.True(result.IsFailure);
    Assert.Equal(PaymentErrors.MessageIdRequired, result.Error);
  }

  [Fact]
  public void Receive_WhenEndToEndIdIsNull_FailsWithEndToEndIdRequired()
  {
    var (debtor, creditor, participants) = CreateValidPartiesAndParticipants();

    var result = Payment.Receive(
      CreateMessageId(),
      null!,
      CreateMoney(10_000L),
      debtor.InstitutionId,
      debtor,
      creditor,
      participants,
      BaseInitiatedAt,
      BaseReceivedAt);

    Assert.True(result.IsFailure);
    Assert.Equal(PaymentErrors.EndToEndIdRequired, result.Error);
  }

  [Fact]
  public void Receive_WhenAmountIsNull_FailsWithAmountRequired()
  {
    var (debtor, creditor, participants) = CreateValidPartiesAndParticipants();

    var result = Payment.Receive(
      CreateMessageId(),
      CreateEndToEndId(),
      null!,
      debtor.InstitutionId,
      debtor,
      creditor,
      participants,
      BaseInitiatedAt,
      BaseReceivedAt);

    Assert.True(result.IsFailure);
    Assert.Equal(PaymentErrors.AmountRequired, result.Error);
  }

  [Fact]
  public void Receive_WhenSenderInstitutionIdIsNull_FailsWithSenderInstitutionRequired()
  {
    var (debtor, creditor, participants) = CreateValidPartiesAndParticipants();

    var result = Payment.Receive(
      CreateMessageId(),
      CreateEndToEndId(),
      CreateMoney(10_000L),
      null!,
      debtor,
      creditor,
      participants,
      BaseInitiatedAt,
      BaseReceivedAt);

    Assert.True(result.IsFailure);
    Assert.Equal(PaymentErrors.SenderInstitutionRequired, result.Error);
  }

  [Theory]
  [InlineData(true, false)]
  [InlineData(false, true)]
  [InlineData(true, true)]
  public void Receive_WhenDebtorOrCreditorIsNull_FailsWithPartyRequired(
    bool nullDebtor,
    bool nullCreditor)
  {
    var (debtor, creditor, participants) = CreateValidPartiesAndParticipants();

    var result = Payment.Receive(
      CreateMessageId(),
      CreateEndToEndId(),
      CreateMoney(10_000L),
      debtor.InstitutionId,
      nullDebtor ? null! : debtor,
      nullCreditor ? null! : creditor,
      participants,
      BaseInitiatedAt,
      BaseReceivedAt);

    Assert.True(result.IsFailure);
    Assert.Equal(PaymentErrors.PartyRequired, result.Error);
  }

  [Fact]
  public void Receive_WhenDebtorAndCreditorShareInstitution_FailsWithSameInstitution()
  {
    var sharedInstitution = CreateInstitutionId();
    var debtor = CreateParty(sharedInstitution, "ACC-1", "Debtor");
    var creditor = CreateParty(sharedInstitution, "ACC-2", "Creditor");

    var result = Payment.Receive(
      CreateMessageId(),
      CreateEndToEndId(),
      CreateMoney(10_000L),
      sharedInstitution,
      debtor,
      creditor,
      CreateDefaultParticipants(debtor, creditor),
      BaseInitiatedAt,
      BaseReceivedAt);

    Assert.True(result.IsFailure);
    Assert.Equal(PaymentErrors.SameInstitution, result.Error);
  }

  #endregion

  #region Receive - Participants Validation

  [Fact]
  public void Receive_WhenParticipantsIsNull_FailsWithParticipantsRequired()
  {
    var (debtor, creditor, _) = CreateValidPartiesAndParticipants();

    var result = Payment.Receive(
      CreateMessageId(),
      CreateEndToEndId(),
      CreateMoney(10_000L),
      debtor.InstitutionId,
      debtor,
      creditor,
      null!,
      BaseInitiatedAt,
      BaseReceivedAt);

    Assert.True(result.IsFailure);
    Assert.Equal(PaymentErrors.ParticipantsRequired, result.Error);
  }

  [Fact]
  public void Receive_WhenParticipantsIsEmpty_FailsWithParticipantsRequired()
  {
    var (debtor, creditor, _) = CreateValidPartiesAndParticipants();

    var result = Payment.Receive(
      CreateMessageId(),
      CreateEndToEndId(),
      CreateMoney(10_000L),
      debtor.InstitutionId,
      debtor,
      creditor,
      Array.Empty<ParticipantInput>(),
      BaseInitiatedAt,
      BaseReceivedAt);

    Assert.True(result.IsFailure);
    Assert.Equal(PaymentErrors.ParticipantsRequired, result.Error);
  }

  [Fact]
  public void Receive_WhenAnyParticipantIsNull_FailsWithInvalidParticipant()
  {
    var (debtor, creditor, participants) = CreateValidPartiesAndParticipants();
    var withNull = participants.Append(null!).ToList();

    var result = Payment.Receive(
      CreateMessageId(),
      CreateEndToEndId(),
      CreateMoney(10_000L),
      debtor.InstitutionId,
      debtor,
      creditor,
      withNull,
      BaseInitiatedAt,
      BaseReceivedAt);

    Assert.True(result.IsFailure);
    Assert.Equal(PaymentErrors.InvalidParticipant, result.Error);
  }

  [Fact]
  public void Receive_WhenParticipantHasUndefinedRole_FailsWithInvalidParticipantRole()
  {
    var (debtor, creditor, participants) = CreateValidPartiesAndParticipants();
    var withInvalidRole = participants
      .Append(new ParticipantInput(
        CreateInstitutionId(),
        CreateAccountId(),
        (ParticipantRole)999))
      .ToList();

    var result = Payment.Receive(
      CreateMessageId(),
      CreateEndToEndId(),
      CreateMoney(10_000L),
      debtor.InstitutionId,
      debtor,
      creditor,
      withInvalidRole,
      BaseInitiatedAt,
      BaseReceivedAt);

    Assert.True(result.IsFailure);
    Assert.Equal(PaymentErrors.InvalidParticipantRole, result.Error);
  }

  [Fact]
  public void Receive_WhenNoDebtorAgent_FailsWithInvalidDebtorAgentCount()
  {
    var (debtor, creditor, _) = CreateValidPartiesAndParticipants();
    var onlyCreditorAgent = new[]
    {
      new ParticipantInput(
        creditor.InstitutionId,
        CreateAccountId(),
        ParticipantRole.CreditorAgent)
    };


    var result = Payment.Receive(
      CreateMessageId(),
      CreateEndToEndId(),
      CreateMoney(10_000L),
      debtor.InstitutionId,
      debtor,
      creditor,
      onlyCreditorAgent,
      BaseInitiatedAt,
      BaseReceivedAt);

    Assert.True(result.IsFailure);
    Assert.Equal(PaymentErrors.InvalidDebtorAgentCount, result.Error);
  }

  [Fact]
  public void Receive_WhenMultipleDebtorAgents_FailsWithInvalidDebtorAgentCount()
  {
    var (debtor, creditor, participants) = CreateValidPartiesAndParticipants();
    var duplicateDebtorAgent = participants
      .Append(new ParticipantInput(
        debtor.InstitutionId,
        CreateAccountId(),
        ParticipantRole.DebtorAgent))
      .ToList();

    var result = Payment.Receive(
      CreateMessageId(),
      CreateEndToEndId(),
      CreateMoney(10_000L),
      debtor.InstitutionId,
      debtor,
      creditor,
      duplicateDebtorAgent,
      BaseInitiatedAt,
      BaseReceivedAt);

    Assert.True(result.IsFailure);
    Assert.Equal(PaymentErrors.InvalidDebtorAgentCount, result.Error);
  }

  [Fact]
  public void Receive_WhenNoCreditorAgent_FailsWithInvalidCreditorAgentCount()
  {
    var (debtor, creditor, _) = CreateValidPartiesAndParticipants();
    var onlyDebtorAgent = new[]
    {
      new ParticipantInput(
        debtor.InstitutionId,
        CreateAccountId(),
        ParticipantRole.DebtorAgent)
    };

    var result = Payment.Receive(
      CreateMessageId(),
      CreateEndToEndId(),
      CreateMoney(10_000L),
      debtor.InstitutionId,
      debtor,
      creditor,
      onlyDebtorAgent,
      BaseInitiatedAt,
      BaseReceivedAt);

    Assert.True(result.IsFailure);
    Assert.Equal(PaymentErrors.InvalidCreditorAgentCount, result.Error);
  }

  [Fact]
  public void Receive_WhenMultipleCreditorAgents_FailsWithInvalidCreditorAgentCount()
  {
    var (debtor, creditor, participants) = CreateValidPartiesAndParticipants();
    var duplicateCreditorAgent = participants
      .Append(new ParticipantInput(
        creditor.InstitutionId,
        CreateAccountId(),
        ParticipantRole.CreditorAgent))
      .ToList();

    var result = Payment.Receive(
      CreateMessageId(),
      CreateEndToEndId(),
      CreateMoney(10_000L),
      debtor.InstitutionId,
      debtor,
      creditor,
      duplicateCreditorAgent,
      BaseInitiatedAt,
      BaseReceivedAt);

    Assert.True(result.IsFailure);
    Assert.Equal(PaymentErrors.InvalidCreditorAgentCount, result.Error);
  }

[Fact]
  public void Receive_WhenDebtorAgentInstitutionMismatchesDebtor_FailsWithDebtorAgentMismatch()
  {
    var (debtor, creditor, _) = CreateValidPartiesAndParticipants();
    var participants = new[]
    {
      new ParticipantInput(
        CreateInstitutionId(),
        CreateAccountId(),
        ParticipantRole.DebtorAgent),
      new ParticipantInput(
        creditor.InstitutionId,
        CreateAccountId(),
        ParticipantRole.CreditorAgent)
    };

    var result = Payment.Receive(
      CreateMessageId(),
      CreateEndToEndId(),
      CreateMoney(10_000L),
      debtor.InstitutionId,
      debtor,
      creditor,
      participants,
      BaseInitiatedAt,
      BaseReceivedAt);

    Assert.True(result.IsFailure);
    Assert.Equal(PaymentErrors.DebtorAgentMismatch, result.Error);
  }

[Fact]
  public void Receive_WhenCreditorAgentInstitutionMismatchesCreditor_FailsWithCreditorAgentMismatch()
  {
    var (debtor, creditor, _) = CreateValidPartiesAndParticipants();
    var participants = new[]
    {
      new ParticipantInput(
        debtor.InstitutionId,
        CreateAccountId(),
        ParticipantRole.DebtorAgent),
      new ParticipantInput(
        CreateInstitutionId(),
        CreateAccountId(),
        ParticipantRole.CreditorAgent)
    };

    var result = Payment.Receive(
      CreateMessageId(),
      CreateEndToEndId(),
      CreateMoney(10_000L),
      debtor.InstitutionId,
      debtor,
      creditor,
      participants,
      BaseInitiatedAt,
      BaseReceivedAt);

    Assert.True(result.IsFailure);
    Assert.Equal(PaymentErrors.CreditorAgentMismatch, result.Error);
  }

  [Fact]
  public void Receive_WhenSameInstitutionAppearsTwiceWithSameRole_FailsWithDuplicateParticipants()
  {
    var (debtor, creditor, participants) = CreateValidPartiesAndParticipants();
    var interInstitution = CreateInstitutionId();

    var withDuplicateRole = participants
      .Concat(
      [
        new ParticipantInput(interInstitution, CreateAccountId(), ParticipantRole.IntermediaryAgent),
        new ParticipantInput(interInstitution, CreateAccountId(), ParticipantRole.IntermediaryAgent)
      ])
      .ToList();

    var result = Payment.Receive(
      CreateMessageId(),
      CreateEndToEndId(),
      CreateMoney(10_000L),
      debtor.InstitutionId,
      debtor,
      creditor,
      withDuplicateRole,
      BaseInitiatedAt,
      BaseReceivedAt);

    Assert.True(result.IsFailure);
    Assert.Equal(PaymentErrors.DuplicateParticipants, result.Error);
  }

  [Fact]
  public void Receive_WhenSameAccountAppearsTwice_FailsWithDuplicateParticipantAccounts()
  {
    var (debtor, creditor, participants) = CreateValidPartiesAndParticipants();
    var duplicateAccountId = participants.First().AccountId;

    var withDuplicateAccount = participants
      .Append(new ParticipantInput(
        CreateInstitutionId(),
        duplicateAccountId,
        ParticipantRole.IntermediaryAgent))
      .ToList();

    var result = Payment.Receive(
      CreateMessageId(),
      CreateEndToEndId(),
      CreateMoney(10_000L),
      debtor.InstitutionId,
      debtor,
      creditor,
      withDuplicateAccount,
      BaseInitiatedAt,
      BaseReceivedAt);

    Assert.True(result.IsFailure);
    Assert.Equal(PaymentErrors.DuplicateParticipantAccounts, result.Error);
  }
  [Fact]
  public void Receive_MutatingCallerParticipantsListAfterReceive_DoesNotAffectPayment()
  {
    var (debtor, creditor, baseParticipants) = CreateValidPartiesAndParticipants();
    var mutableList = baseParticipants.ToList();

    var result = Payment.Receive(
      CreateMessageId(),
      CreateEndToEndId(),
      CreateMoney(10_000L),
      debtor.InstitutionId,
      debtor,
      creditor,
      mutableList,
      BaseInitiatedAt,
      BaseReceivedAt);

    mutableList.Clear();

    Assert.True(result.IsSuccess);
    Assert.Equal(2, result.Value.Participants.Count);
  }

  #endregion

  #region Receive - Initiation Timestamp Boundaries

  [Fact]
  public void Receive_WhenInitiatedAtEqualsUpperToleranceBoundary_Succeeds()
  {
    var (debtor, creditor, participants) = CreateValidPartiesAndParticipants();
    var initiatedAt = BaseReceivedAt.AddSeconds(60);

    var result = Payment.Receive(
      CreateMessageId(),
      CreateEndToEndId(),
      CreateMoney(10_000L),
      debtor.InstitutionId,
      debtor,
      creditor,
      participants,
      initiatedAt,
      BaseReceivedAt);

    Assert.True(result.IsSuccess);
  }

  [Fact]
  public void Receive_WhenInitiatedAtExceedsFutureTolerance_FailsWithFutureInitiationDate()
  {
    var (debtor, creditor, participants) = CreateValidPartiesAndParticipants();
    var initiatedAt = BaseReceivedAt.AddSeconds(61);

    var result = Payment.Receive(
      CreateMessageId(),
      CreateEndToEndId(),
      CreateMoney(10_000L),
      debtor.InstitutionId,
      debtor,
      creditor,
      participants,
      initiatedAt,
      BaseReceivedAt);

    Assert.True(result.IsFailure);
    Assert.Equal(PaymentErrors.FutureInitiationDate, result.Error);
  }

  [Fact]
  public void Receive_WhenInitiatedAtEqualsMaximumAgeBoundary_Succeeds()
  {
    var (debtor, creditor, participants) = CreateValidPartiesAndParticipants();
    var initiatedAt = BaseReceivedAt.AddHours(-24);

    var result = Payment.Receive(
      CreateMessageId(),
      CreateEndToEndId(),
      CreateMoney(10_000L),
      debtor.InstitutionId,
      debtor,
      creditor,
      participants,
      initiatedAt,
      BaseReceivedAt);

    Assert.True(result.IsSuccess);
  }

  [Fact]
  public void Receive_WhenInitiatedAtExceedsMaximumAge_FailsWithExpiredInitiationDate()
  {
    var (debtor, creditor, participants) = CreateValidPartiesAndParticipants();
    var initiatedAt = BaseReceivedAt.AddHours(-24).AddSeconds(-1);

    var result = Payment.Receive(
      CreateMessageId(),
      CreateEndToEndId(),
      CreateMoney(10_000L),
      debtor.InstitutionId,
      debtor,
      creditor,
      participants,
      initiatedAt,
      BaseReceivedAt);

    Assert.True(result.IsFailure);
    Assert.Equal(PaymentErrors.ExpiredInitiationDate, result.Error);
  }

  #endregion

  #region RecordValidationResult

  [Fact]
  public void RecordValidationResult_WhenValid_AddsResultAndRaisesDomainEvent()
  {
    var payment = CreatePendingPayment();
    payment.ClearDomainEvents();

    var checkedAt = BaseReceivedAt.AddSeconds(5);
    var now = BaseReceivedAt.AddSeconds(6);

    var result = payment.RecordValidationResult(
      ValidationCheckType.Schema,
      ValidationOutcome.Pass,
      checkedAt,
      now);

    Assert.True(result.IsSuccess);

    var validationResult = Assert.Single(payment.ValidationResults);
    Assert.Equal(payment.Id, validationResult.PaymentId);
    Assert.Equal(ValidationCheckType.Schema, validationResult.CheckType);
    Assert.True(validationResult.Passed);

    var domainEvent = Assert.Single(payment.GetDomainEvents());
    var recorded = Assert.IsType<PaymentRecordedValidationDomainEvent>(domainEvent);
    Assert.Equal(payment.Id, recorded.PaymentId);
    Assert.Equal(ValidationCheckType.Schema, recorded.CheckType);
    Assert.Equal(ValidationOutcome.Pass, recorded.Outcome);
    Assert.Equal(checkedAt, recorded.OccurredAt);
  }

  [Fact]
  public void RecordValidationResult_WhenCheckTypeIsUndefined_FailsWithInvalidCheckType()
  {
    var payment = CreatePendingPayment();

    var result = payment.RecordValidationResult(
      (ValidationCheckType)999,
      ValidationOutcome.Pass,
      BaseReceivedAt,
      BaseReceivedAt);

    Assert.True(result.IsFailure);
    Assert.Equal(PaymentErrors.InvalidCheckType, result.Error);
  }

  [Fact]
  public void RecordValidationResult_WhenOutcomeIsUndefined_FailsWithInvalidOutcome()
  {
    var payment = CreatePendingPayment();

    var result = payment.RecordValidationResult(
      ValidationCheckType.Schema,
      (ValidationOutcome)999,
      BaseReceivedAt,
      BaseReceivedAt);

    Assert.True(result.IsFailure);
    Assert.Equal(PaymentErrors.InvalidOutcome, result.Error);
  }

  [Fact]
  public void RecordValidationResult_WhenPaymentIsNotPending_FailsWithNotPending()
  {
    var payment = CreateValidatedPayment();

    var result = payment.RecordValidationResult(
      ValidationCheckType.Schema,
      ValidationOutcome.Pass,
      BaseReceivedAt,
      BaseReceivedAt);

    Assert.True(result.IsFailure);
    Assert.Equal(PaymentErrors.NotPending, result.Error);
  }

  [Fact]
  public void RecordValidationResult_WhenCheckAlreadyRecorded_FailsWithCheckAlreadyRecorded()
  {
    var payment = CreatePendingPayment();
    payment.RecordValidationResult(
      ValidationCheckType.Sanctions,
      ValidationOutcome.Pass,
      BaseReceivedAt,
      BaseReceivedAt);

    var duplicateResult = payment.RecordValidationResult(
      ValidationCheckType.Sanctions,
      ValidationOutcome.Fail,
      BaseReceivedAt.AddSeconds(1),
      BaseReceivedAt.AddSeconds(1));

    Assert.True(duplicateResult.IsFailure);
    Assert.Equal(PaymentErrors.CheckAlreadyRecorded, duplicateResult.Error);
    Assert.Single(payment.ValidationResults);
  }

  #endregion

  #region CompleteValidation

  [Fact]
  public void CompleteValidation_WhenAllRequiredChecksPass_TransitionsToValidatedAndRaisesEvent()
  {
    var payment = CreatePendingPayment();
    RecordAllRequiredChecks(payment, ValidationOutcome.Pass);
    payment.ClearDomainEvents();

    var completedAt = BaseReceivedAt.AddSeconds(10);

    var result = payment.CompleteValidation(completedAt);

    Assert.True(result.IsSuccess);
    Assert.Equal(PaymentStatus.Validated, payment.Status);

    var statusEvent = Assert.Single(
      payment.StatusEvents,
      e => e.EventType == PaymentEventType.Validated);
    Assert.Equal(completedAt, statusEvent.OccurredAt);

    var domainEvent = Assert.Single(payment.GetDomainEvents());
    var completed = Assert.IsType<PaymentValidationCompletedDomainEvent>(domainEvent);
    Assert.Equal(payment.Id, completed.PaymentId);
    Assert.Equal(completedAt, completed.OccurredAt);
  }

  [Fact]
  public void CompleteValidation_WhenAnyRequiredCheckFails_TransitionsToRejectedWithDetails()
  {
    var payment = CreatePendingPayment();
    payment.RecordValidationResult(ValidationCheckType.Schema, ValidationOutcome.Pass, BaseReceivedAt, BaseReceivedAt);
    payment.RecordValidationResult(ValidationCheckType.Sanctions, ValidationOutcome.Fail, BaseReceivedAt, BaseReceivedAt);
    payment.RecordValidationResult(ValidationCheckType.Duplicate, ValidationOutcome.Pass, BaseReceivedAt, BaseReceivedAt);
    payment.RecordValidationResult(ValidationCheckType.Membership, ValidationOutcome.Fail, BaseReceivedAt, BaseReceivedAt);
    payment.ClearDomainEvents();

    var rejectedAt = BaseReceivedAt.AddSeconds(10);

    var result = payment.CompleteValidation(rejectedAt);

    Assert.True(result.IsSuccess);
    Assert.Equal(PaymentStatus.Rejected, payment.Status);

    var statusEvent = Assert.Single(
      payment.StatusEvents,
      e => e.EventType == PaymentEventType.Rejected);
    Assert.Equal(rejectedAt, statusEvent.OccurredAt);
    Assert.NotNull(statusEvent.Details);
    Assert.Contains("Failed checks:", statusEvent.Details);
    Assert.Contains(nameof(ValidationCheckType.Sanctions), statusEvent.Details);
    Assert.Contains(nameof(ValidationCheckType.Membership), statusEvent.Details);

    var domainEvent = Assert.Single(payment.GetDomainEvents());
    var failed = Assert.IsType<PaymentValidationFailedDomainEvent>(domainEvent);
    Assert.Equal(payment.Id, failed.PaymentId);
    Assert.Equal(rejectedAt, failed.OccurredAt);
  }

  [Fact]
  public void CompleteValidation_WhenPaymentIsNotPending_FailsWithNotPending()
  {
    var payment = CreateValidatedPayment();

    var result = payment.CompleteValidation(BaseReceivedAt.AddSeconds(20));

    Assert.True(result.IsFailure);
    Assert.Equal(PaymentErrors.NotPending, result.Error);
  }

  [Theory]
  [InlineData(ValidationCheckType.Schema)]
  [InlineData(ValidationCheckType.Sanctions)]
  [InlineData(ValidationCheckType.Duplicate)]
  [InlineData(ValidationCheckType.Membership)]
  public void CompleteValidation_WhenAnyRequiredCheckIsMissing_FailsWithValidationIncomplete(
    ValidationCheckType missingCheck)
  {
    var payment = CreatePendingPayment();
    var requiredChecks = new[]
    {
      ValidationCheckType.Schema,
      ValidationCheckType.Sanctions,
      ValidationCheckType.Duplicate,
      ValidationCheckType.Membership
    };

    foreach (var check in requiredChecks.Where(c => c != missingCheck))
    {
      var recorded = payment.RecordValidationResult(
        check,
        ValidationOutcome.Pass,
        BaseReceivedAt,
        BaseReceivedAt);
      Assert.True(recorded.IsSuccess);
    }

    var result = payment.CompleteValidation(BaseReceivedAt.AddSeconds(10));

    Assert.True(result.IsFailure);
    Assert.Equal(PaymentErrors.ValidationIncomplete, result.Error);
    Assert.Equal(PaymentStatus.Pending, payment.Status);
  }

  #endregion

  #region MarkAsReturned & State Transitions

  #endregion

  #region Test Data Builders

  private static Payment CreatePendingPayment()
  {
    var (debtor, creditor, participants) = CreateValidPartiesAndParticipants();

    var result = Payment.Receive(
      CreateMessageId(),
      CreateEndToEndId(),
      CreateMoney(10_000L),
      debtor.InstitutionId,
      debtor,
      creditor,
      participants,
      BaseInitiatedAt,
      BaseReceivedAt);

    Assert.True(result.IsSuccess);
    return result.Value;
  }

  private static Payment CreateValidatedPayment()
  {
    var payment = CreatePendingPayment();
    RecordAllRequiredChecks(payment, ValidationOutcome.Pass);
    var completed = payment.CompleteValidation(BaseReceivedAt.AddSeconds(10));
    Assert.True(completed.IsSuccess);
    return payment;
  }

  private static void RecordAllRequiredChecks(Payment payment, ValidationOutcome outcome)
  {
    var requiredChecks = new[]
    {
      ValidationCheckType.Schema,
      ValidationCheckType.Sanctions,
      ValidationCheckType.Duplicate,
      ValidationCheckType.Membership
    };

    foreach (var check in requiredChecks)
    {
      var recorded = payment.RecordValidationResult(
        check,
        outcome,
        BaseReceivedAt,
        BaseReceivedAt);
      Assert.True(recorded.IsSuccess);
    }
  }

  private static (
    PaymentParty Debtor,
    PaymentParty Creditor,
    IReadOnlyCollection<ParticipantInput> Participants)
    CreateValidPartiesAndParticipants()
  {
    var debtor = CreateParty(CreateInstitutionId(), "ACC-DEBTOR", "Debtor Corp");
    var creditor = CreateParty(CreateInstitutionId(), "ACC-CREDITOR", "Creditor Corp");
    var participants = CreateDefaultParticipants(debtor, creditor);
    return (debtor, creditor, participants);
  }

private static IReadOnlyCollection<ParticipantInput> CreateDefaultParticipants(
    PaymentParty debtor,
    PaymentParty creditor) =>
  [
    new ParticipantInput(
      debtor.InstitutionId,
      CreateAccountId(),
      ParticipantRole.DebtorAgent),
    new ParticipantInput(
      creditor.InstitutionId,
      CreateAccountId(),
      ParticipantRole.CreditorAgent)
  ];

  private static MessageId CreateMessageId(string value = "MSG-20261201-0001")
  {
    var result = MessageId.Create(value);
    Assert.True(result.IsSuccess);
    return result.Value;
  }

  private static EndToEndId CreateEndToEndId(string value = "E2E-20261201-0001")
  {
    var result = EndToEndId.Create(value);
    Assert.True(result.IsSuccess);
    return result.Value;
  }

  private static Money CreateMoney(long amount = 10_000L, string currencyCode = "USD")
  {
    var currencyResult = Currency.Create(currencyCode);
    Assert.True(currencyResult.IsSuccess);

    var moneyResult = Money.Create(amount, currencyResult.Value);
    Assert.True(moneyResult.IsSuccess);
    return moneyResult.Value;
  }

  private static InstitutionId CreateInstitutionId(Guid? value = null)
  {
    var idResult = InstitutionId.Create(value ?? Guid.CreateVersion7());
    Assert.True(idResult.IsSuccess);
    return idResult.Value;
  }

  private static AccountId CreateAccountId(Guid? value = null)
  {
    var idResult = AccountId.Create(value ?? Guid.CreateVersion7());
    Assert.True(idResult.IsSuccess);
    return idResult.Value;
  }

  private static PaymentParty CreateParty(
    InstitutionId institutionId,
    string accountNumber,
    string name)
  {
    var partyAccountNumber = PartyAccountNumber.Create(accountNumber).Value;
    var partyName = Name.Create(name).Value;
    var partyResult = PaymentParty.Create(partyAccountNumber, partyName, institutionId);
    Assert.True(partyResult.IsSuccess);
    return partyResult.Value;
  }

  #endregion
}