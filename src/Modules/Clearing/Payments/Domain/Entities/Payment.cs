using OnePlatform.Clearing.Institutions.Domain.ValueObjects;
using OnePlatform.Clearing.Payments.Domain.DomainEvents;
using OnePlatform.Clearing.Payments.Domain.Enums;
using OnePlatform.Clearing.Payments.Domain.ValueObjects;
using OnePlatform.Clearing.Shared.Domain.Entities;
using OnePlatform.Clearing.Shared.Domain.Exceptions;
using OnePlatform.Clearing.Shared.Domain.ValueObjects;

namespace OnePlatform.Clearing.Payments.Domain.Entities;

public sealed class Payment : AggregateRoot<PaymentId>
{
  private static readonly TimeSpan MaximumInitiationAge =
    TimeSpan.FromHours(24);

  private static readonly TimeSpan FutureInitiationTolerance =
    TimeSpan.FromSeconds(60);

  private static readonly ValidationCheckType[] RequiredChecks =
  [
    ValidationCheckType.Schema,
    ValidationCheckType.Sanctions,
    ValidationCheckType.Duplicate,
    ValidationCheckType.Membership
  ];

  // ISO 20022 identifiers.
  public MessageId MessageId { get; private set; }
  public EndToEndId EndToEndId { get; private set; }

  // References the original payment when this payment is a return.
  // TODO: nothing sets this yet. Add a factory (for example Payment.CreateReturn)
  // once the business rules for returns are defined.
  public PaymentId? ReturnOf { get; private set; }

  public Money Amount { get; private set; }

  // The institution that submitted the payment message.
  // It is not necessarily the debtor's institution.
  public InstitutionId SenderInstitutionId { get; private set; }

  public PaymentParty Debtor { get; private set; }
  public PaymentParty Creditor { get; private set; }

  public PaymentType PaymentType { get; private set; }
  public PaymentStatus Status { get; private set; }

  public DateTimeOffset InitiatedAt { get; private set; }

  private readonly List<Participant> _participants = [];
  public IReadOnlyCollection<Participant> Participants => _participants.AsReadOnly();

  private readonly List<ValidationResult> _validationResults = [];
  public IReadOnlyCollection<ValidationResult> ValidationResults => _validationResults.AsReadOnly();

  private readonly List<StatusEvent> _statusEvents = [];
  public IReadOnlyCollection<StatusEvent> StatusEvents => _statusEvents.AsReadOnly();

  // Optimistic concurrency token.
  public byte[] RowVersion { get; private set; } = [];

  // Required by the ORM.
  private Payment() : base(null!)
  {
    MessageId = null!;
    EndToEndId = null!;
    Amount = null!;
    SenderInstitutionId = null!;
    Debtor = null!;
    Creditor = null!;
  }

  private Payment(
    PaymentId id,
    MessageId messageId,
    EndToEndId endToEndId,
    Money amount,
    InstitutionId senderInstitutionId,
    PaymentParty debtor,
    PaymentParty creditor,
    IReadOnlyCollection<Participant> participants,
    DateTimeOffset initiatedAt
  ) : base(id)
  {
    MessageId = messageId;
    EndToEndId = endToEndId;
    Amount = amount;
    SenderInstitutionId = senderInstitutionId;
    Debtor = debtor;
    Creditor = creditor;

    _participants.AddRange(participants);

    InitiatedAt = initiatedAt;
    PaymentType = PaymentType.CreditTransfer;
    Status = PaymentStatus.Pending;
  }

  #region Factory

  public static Result<Payment> Receive(
    MessageId messageId,
    EndToEndId endToEndId,
    Money amount,
    InstitutionId senderInstitutionId,
    PaymentParty debtor,
    PaymentParty creditor,
    IReadOnlyCollection<ParticipantInput> participants,
    DateTimeOffset initiatedAt,
    DateTimeOffset receivedAt
  )
  {
    if (messageId is null)
      return Result.Failure<Payment>(PaymentErrors.MessageIdRequired);

    if (endToEndId is null)
      return Result.Failure<Payment>(PaymentErrors.EndToEndIdRequired);

    // NOTE: Money is expected to guarantee amount > 0 in its own factory.
    // If it does not, add that check here.
    if (amount is null)
      return Result.Failure<Payment>(PaymentErrors.AmountRequired);

    if (senderInstitutionId is null)
      return Result.Failure<Payment>(PaymentErrors.SenderInstitutionRequired);

    if (debtor is null || creditor is null)
      return Result.Failure<Payment>(PaymentErrors.PartyRequired);

    var partiesValidation = ValidateParties(debtor, creditor);

    if (partiesValidation.IsFailure)
      return Result.Failure<Payment>(partiesValidation.Error);

    var participantsValidation = ValidateParticipants(
      participants,
      debtor,
      creditor
    );

    if (participantsValidation.IsFailure)
      return Result.Failure<Payment>(participantsValidation.Error);

    var dateValidation = ValidateInitiatedAt(initiatedAt, receivedAt);

    if (dateValidation.IsFailure)
      return Result.Failure<Payment>(dateValidation.Error);

    // Use the validated snapshot, not the original collection.
    var validatedParticipants = participantsValidation.Value;

    var paymentId = PaymentId.New();

    var paymentParticipants = new List<Participant>(validatedParticipants.Count);

    foreach (var participantInput in validatedParticipants)
    {
      var participantResult = Participant.Create(
        participantInput.InstitutionId,
        participantInput.AccountId,
        participantInput.Role
      );

      if (participantResult.IsFailure)
        return Result.Failure<Payment>(participantResult.Error);

      paymentParticipants.Add(participantResult.Value);
    }

    var receivedEvent = StatusEvent.Create(
      paymentId,
      PaymentEventType.Received,
      receivedAt,
      receivedAt,
      null
    );

    if (receivedEvent.IsFailure)
      return Result.Failure<Payment>(receivedEvent.Error);

    var payment = new Payment(
      paymentId,
      messageId,
      endToEndId,
      amount,
      senderInstitutionId,
      debtor,
      creditor,
      paymentParticipants,
      initiatedAt
    );

    payment._statusEvents.Add(receivedEvent.Value);

    payment.RaiseDomainEvent(
      new PaymentReceivedDomainEvent(
        payment.Id,
        PaymentEventType.Received,
        receivedAt,
        null)
    );

    return Result.Success(payment);
  }

  #endregion

  #region Initial validation

  private static Result ValidateParties(
    PaymentParty debtor,
    PaymentParty creditor
  )
  {
    // Debtor and creditor must belong to different institutions.
    // This also covers the "same account" case, because an account
    // belongs to exactly one institution.
    if (debtor.InstitutionId == creditor.InstitutionId)
      return Result.Failure(PaymentErrors.SameInstitution);

    return Result.Success();
  }

  private static Result<IReadOnlyCollection<ParticipantInput>>
    ValidateParticipants(
      IReadOnlyCollection<ParticipantInput> participants,
      PaymentParty debtor,
      PaymentParty creditor
    )
  {
    if (participants is null || participants.Count == 0)
      return Result.Failure<IReadOnlyCollection<ParticipantInput>>(
        PaymentErrors.ParticipantsRequired);

    // Create a stable snapshot before validation.
    var items = participants.ToArray();

    if (items.Any(p => p is null))
      return Result.Failure<IReadOnlyCollection<ParticipantInput>>(
        PaymentErrors.InvalidParticipant);

    // Every participant must have a defined role.
    if (items.Any(p => !Enum.IsDefined(p.Role)))
      return Result.Failure<IReadOnlyCollection<ParticipantInput>>(
        PaymentErrors.InvalidParticipantRole);

    // Exactly one DebtorAgent is required.
    var debtorAgents = items
      .Where(p => p.Role == ParticipantRole.DebtorAgent)
      .ToArray();

    if (debtorAgents.Length != 1)
      return Result.Failure<IReadOnlyCollection<ParticipantInput>>(
        PaymentErrors.InvalidDebtorAgentCount);

    // Exactly one CreditorAgent is required.
    var creditorAgents = items
      .Where(p => p.Role == ParticipantRole.CreditorAgent)
      .ToArray();

    if (creditorAgents.Length != 1)
      return Result.Failure<IReadOnlyCollection<ParticipantInput>>(
        PaymentErrors.InvalidCreditorAgentCount);

    // DebtorAgent must match the debtor's institution.
    if (debtorAgents[0].InstitutionId != debtor.InstitutionId)
      return Result.Failure<IReadOnlyCollection<ParticipantInput>>(
        PaymentErrors.DebtorAgentMismatch);

    // CreditorAgent must match the creditor's institution.
    if (creditorAgents[0].InstitutionId != creditor.InstitutionId)
      return Result.Failure<IReadOnlyCollection<ParticipantInput>>(
        PaymentErrors.CreditorAgentMismatch);

    // An institution cannot participate more than once with the same role.
    // Because DebtorAgent and CreditorAgent are already limited to one each,
    // this can only trigger for any other role (for example an intermediary).
    // IMPORTANT: GroupBy relies on InstitutionId and AccountId having value
    // equality (Equals/GetHashCode). If they are plain classes, duplicates
    // will never be detected.
    var hasDuplicateParticipants = items
      .GroupBy(p => new { p.InstitutionId, p.Role })
      .Any(group => group.Count() > 1);

    if (hasDuplicateParticipants)
      return Result.Failure<IReadOnlyCollection<ParticipantInput>>(
        PaymentErrors.DuplicateParticipants);

    // An account cannot participate more than once.
    var hasDuplicateAccounts = items
      .GroupBy(p => p.AccountId)
      .Any(group => group.Count() > 1);

    if (hasDuplicateAccounts)
      return Result.Failure<IReadOnlyCollection<ParticipantInput>>(
        PaymentErrors.DuplicateParticipantAccounts);

    return Result.Success<IReadOnlyCollection<ParticipantInput>>(
      Array.AsReadOnly(items));
  }

  private static Result ValidateInitiatedAt(
    DateTimeOffset initiatedAt,
    DateTimeOffset receivedAt
  )
  {
    if (initiatedAt > receivedAt.Add(FutureInitiationTolerance))
      return Result.Failure(PaymentErrors.FutureInitiationDate);

    if (initiatedAt < receivedAt.Subtract(MaximumInitiationAge))
      return Result.Failure(PaymentErrors.ExpiredInitiationDate);

    return Result.Success();
  }

  #endregion

  #region Validation lifecycle

  public Result RecordValidationResult(
    ValidationCheckType checkType,
    ValidationOutcome outcome,
    DateTimeOffset checkedAt,
    DateTimeOffset now)
  {
    if (!Enum.IsDefined(checkType))
      return Result.Failure(PaymentErrors.InvalidCheckType);

    if (!Enum.IsDefined(outcome))
      return Result.Failure(PaymentErrors.InvalidOutcome);

    if (Status != PaymentStatus.Pending)
      return Result.Failure(PaymentErrors.NotPending);

    if (_validationResults.Any(v => v.CheckType == checkType))
      return Result.Failure(PaymentErrors.CheckAlreadyRecorded);

    var validationResult = ValidationResult.Create(
      Id,
      checkType,
      outcome,
      checkedAt,
      now
    );

    if (validationResult.IsFailure)
      return Result.Failure(validationResult.Error);

    _validationResults.Add(validationResult.Value);

    // The event now carries the payment Id, like the other events.
    RaiseDomainEvent(
      new PaymentRecordedValidationDomainEvent(
        Id,
        checkType,
        outcome,
        checkedAt
      )
    );

    return Result.Success();
  }

  public Result CompleteValidation(DateTimeOffset at)
  {
    if (Status != PaymentStatus.Pending)
      return Result.Failure(PaymentErrors.NotPending);

    var allRecorded = RequiredChecks.All(
      required => _validationResults.Any(
        result => result.CheckType == required));

    if (!allRecorded)
      return Result.Failure(PaymentErrors.ValidationIncomplete);

    var failedChecks = _validationResults
      .Where(result =>
        RequiredChecks.Contains(result.CheckType) &&
        !result.Passed)
      .Select(result => result.CheckType)
      .ToArray();

    if (failedChecks.Length == 0)
    {
      var transitionResult = ChangeStatusTo(
        PaymentStatus.Validated,
        PaymentEventType.Validated,
        at
      );

      if (transitionResult.IsFailure)
        return transitionResult;

      RaiseDomainEvent(
        new PaymentValidationCompletedDomainEvent(Id, at)
      );

      return Result.Success();
    }

    var details = "Failed checks: " + string.Join(", ", failedChecks);

    var rejectionResult = ChangeStatusTo(
      PaymentStatus.Rejected,
      PaymentEventType.Rejected,
      at,
      details
    );

    if (rejectionResult.IsFailure)
      return rejectionResult;

    RaiseDomainEvent(
      new PaymentValidationFailedDomainEvent(Id, at)
    );

    return Result.Success();
  }

  #endregion

  #region Payment lifecycle

  #endregion

  #region State transitions

  private static bool CanTransition(
    PaymentStatus current,
    PaymentStatus next) =>
    (current, next) switch
    {
      (PaymentStatus.Pending, PaymentStatus.Validated) => true,
      (PaymentStatus.Pending, PaymentStatus.Rejected) => true,

      // (PaymentStatus.Validated, PaymentStatus.Settled) => true, // correspond to other processes

      // (PaymentStatus.Settled, PaymentStatus.Final) => true,
      // (PaymentStatus.Settled, PaymentStatus.Returned) => true,

      // (PaymentStatus.Final, PaymentStatus.Returned) => true,

      _ => false
    };

  private Result ChangeStatusTo(
    PaymentStatus next,
    PaymentEventType eventType,
    DateTimeOffset at,
    string? details = null)
  {
    if (!CanTransition(Status, next))
      return Result.Failure(PaymentErrors.InvalidTransition);

    var statusEvent = StatusEvent.Create(
      Id,
      eventType,
      at,
      at,
      details
    );

    if (statusEvent.IsFailure)
      return Result.Failure(statusEvent.Error);

    // Mutate only after all validations and event creation succeed.
    Status = next;
    _statusEvents.Add(statusEvent.Value);

    return Result.Success();
  }

  #endregion
}

#region Payment Errors
public static class PaymentErrors
{
  // Required arguments.
  public static readonly Error MessageIdRequired = new(
    "Payment.MessageIdRequired",
    "Message Id is required."
  );

  public static readonly Error EndToEndIdRequired = new(
    "Payment.EndToEndIdRequired",
    "End-to-End ID is required."
  );

  public static readonly Error AmountRequired = new(
    "Payment.AmountRequired",
    "Amount is required."
  );

  public static readonly Error SenderInstitutionRequired = new(
    "Payment.SenderInstitutionRequired",
    "Sender institution ID is required."
  );

  public static readonly Error PartyRequired = new(
    "Payment.PartyRequired",
    "Party is required."
  );

  // Parties.
  public static readonly Error SameInstitution = new(
    "Payment.SameInstitution",
    "Debtor and creditor cannot belong to the same institution."
  );

  // Participants.
  public static readonly Error ParticipantsRequired = new(
    "Payment.ParticipantsRequired",
    "Participants are required."
  );

  public static readonly Error InvalidParticipant = new(
    "Payment.InvalidParticipant",
    "A participant cannot be null."
  );

  public static readonly Error InvalidParticipantRole = new(
    "Payment.InvalidParticipantRole",
    "A participant has an invalid role."
  );

  public static readonly Error InvalidDebtorAgentCount = new(
    "Payment.InvalidDebtorAgentCount",
    "A payment must have exactly one debtor agent."
  );

  public static readonly Error InvalidCreditorAgentCount = new(
    "Payment.InvalidCreditorAgentCount",
    "A payment must have exactly one creditor agent."
  );

  public static readonly Error DebtorAgentMismatch = new(
    "Payment.DebtorAgentMismatch",
    "The debtor agent participant must match the debtor institution."
  );

  public static readonly Error CreditorAgentMismatch = new(
    "Payment.CreditorAgentMismatch",
    "The creditor agent participant must match the creditor institution."
  );

  public static readonly Error DuplicateParticipants = new(
    "Payment.DuplicateParticipants",
    "An institution cannot participate more than once with the same role."
  );

  public static readonly Error DuplicateParticipantAccounts = new(
    "Payment.DuplicateParticipantAccounts",
    "Participants cannot have the same account."
  );

  // Initiation date.
  public static readonly Error FutureInitiationDate = new(
    "Payment.FutureInitiationDate",
    "The payment initiation date cannot be in the future."
  );

  public static readonly Error ExpiredInitiationDate = new(
    "Payment.ExpiredInitiationDate",
    "The payment initiation date exceeds the maximum allowed age."
  );

  // Validation lifecycle.
  public static readonly Error InvalidCheckType = new(
    "Payment.InvalidCheckType",
    "Validation check type is not valid."
  );

  public static readonly Error InvalidOutcome = new(
    "Payment.InvalidOutcome",
    "Validation outcome is not valid."
  );

  public static readonly Error NotPending = new(
    "Payment.NotPending",
    "The payment is not pending."
  );

  public static readonly Error CheckAlreadyRecorded = new(
    "Payment.CheckAlreadyRecorded",
    "This validation check was already recorded."
  );

  public static readonly Error ValidationIncomplete = new(
    "Payment.ValidationIncomplete",
    "All validation checks must be recorded first."
  );

  // State transitions.
  public static readonly Error InvalidTransition = new(
    "Payment.InvalidTransition",
    "This status change is not allowed."
  );

  // Not used inside the domain. Kept because the persistence layer
  // can use it when a RowVersion conflict happens. Remove it if it does not.
  public static readonly Error ConcurrencyConflict = new(
    "Payment.ConcurrencyConflict",
    "The payment was modified by another process. Reload it and try again."
  );
}
#endregion