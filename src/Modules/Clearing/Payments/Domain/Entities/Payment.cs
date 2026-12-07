using OnePlatform.Clearing.Institutions.Domain.ValueObjects;
using OnePlatform.Clearing.Payments.Domain.Events;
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

  public Money Amount { get; private set; }

  // The institution that submitted the payment message.
  // It is not necessarily the debtor's institution.
  public InstitutionId SenderInstitutionId { get; private set; }

  public PaymentParty Debtor { get; private set; }
  public PaymentParty Creditor { get; private set; }

  public PaymentType PaymentType { get; private set; }
  public PaymentStatus Status { get; private set; }

  public DateTimeOffset InitiatedAt { get; private set; }
  public DateTimeOffset ReceivedAt { get; private set; }

  private readonly List<PaymentAgent> _agents = [];
  public IReadOnlyCollection<PaymentAgent> Agents => _agents.AsReadOnly();

  private readonly List<ValidationResult> _validationResults = [];
  public IReadOnlyCollection<ValidationResult> ValidationResults => _validationResults.AsReadOnly();

  private readonly List<StatusEvent> _statusEvents = [];
  public IReadOnlyCollection<StatusEvent> StatusEvents => _statusEvents.AsReadOnly();

  // Optimistic concurrency token.
  private byte[] RowVersion { get; set; } = [];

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
    IReadOnlyCollection<PaymentAgent> agents,
    DateTimeOffset initiatedAt,
    DateTimeOffset receivedAt
  ) : base(id)
  {
    MessageId = messageId;
    EndToEndId = endToEndId;
    Amount = amount;
    SenderInstitutionId = senderInstitutionId;
    Debtor = debtor;
    Creditor = creditor;

    _agents.AddRange(agents);

    InitiatedAt = initiatedAt;
    ReceivedAt = receivedAt;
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
    IReadOnlyCollection<PaymentAgent> agents,
    DateTimeOffset initiatedAt,
    DateTimeOffset receivedAt
  )
  {
    if (messageId is null)
      return Result.Failure<Payment>(PaymentErrors.MessageIdRequired);

    if (endToEndId is null)
      return Result.Failure<Payment>(PaymentErrors.EndToEndIdRequired);

    if (amount is null)
      return Result.Failure<Payment>(PaymentErrors.AmountRequired);

    if (senderInstitutionId is null)
      return Result.Failure<Payment>(PaymentErrors.SenderInstitutionRequired);

    if (debtor is null || creditor is null)
      return Result.Failure<Payment>(PaymentErrors.PartyRequired);

    var initiationTimeValidation = ValidateInitiatedAt(
        initiatedAt,
        receivedAt);

    if (initiationTimeValidation.IsFailure)
        return Result.Failure<Payment>(
            initiationTimeValidation.Error);

    var partiesValidation = ValidateParties(debtor, creditor);

    if (partiesValidation.IsFailure)
      return Result.Failure<Payment>(partiesValidation.Error);

    var agentsValidation = ValidateAgents(
      agents,
      debtor,
      creditor
    );

    if (agentsValidation.IsFailure)
      return Result.Failure<Payment>(agentsValidation.Error);

    // should be contained into the agents
    var senderValidation = ValidateSenderInstitution(
        senderInstitutionId,
        agentsValidation.Value);

    if (senderValidation.IsFailure)
        return Result.Failure<Payment>(senderValidation.Error);

    // Use the validated snapshot, not the original collection.
    var paymentAgents = agentsValidation.Value;

    var paymentId = PaymentId.New();

    var receivedEvent = StatusEvent.Create(
      paymentId,
      PaymentEventType.Received,
      receivedAt,
      null
    );

    if (receivedEvent.IsFailure)
      return Result.Failure<Payment>(receivedEvent.Error);

    var paymentReceivedEvent = new PaymentReceivedDomainEvent(
        paymentId,
        PaymentEventType.Received,
        initiatedAt,
        receivedAt,
        null);

    var payment = new Payment(
      paymentId,
      messageId,
      endToEndId,
      amount,
      senderInstitutionId,
      debtor,
      creditor,
      paymentAgents,
      initiatedAt,
      receivedAt
    );

    payment._statusEvents.Add(receivedEvent.Value);
    payment.RaiseDomainEvent(paymentReceivedEvent);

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
    if (debtor.InstitutionId == creditor.InstitutionId)
      return Result.Failure(PaymentErrors.SameInstitution);

    return Result.Success();
  }

  private static Result<IReadOnlyCollection<PaymentAgent>>
    ValidateAgents(
      IReadOnlyCollection<PaymentAgent> agents,
      PaymentParty debtor,
      PaymentParty creditor
    )
  {
    // agent's list should have at least 2 elements
    if (agents is null || agents.Count < 2)
      return Result.Failure<IReadOnlyCollection<PaymentAgent>>(
        PaymentErrors.PaymentAgentRequired);

    // Create a stable snapshot before validation.
    var items = agents.ToArray();

    if (items.Any(p => p is null))
      return Result.Failure<IReadOnlyCollection<PaymentAgent>>(
        PaymentErrors.InvalidPaymentAgent);

    // Every agent must have a defined role.
    if (items.Any(p => !Enum.IsDefined(p.Role)))
      return Result.Failure<IReadOnlyCollection<PaymentAgent>>(
        PaymentErrors.InvalidPaymentAgentRole);

    // An institution cannot participate more than once with the same role.
    // Because DebtorAgent and CreditorAgent are already limited to one each,
    // this can only trigger for any other role (for example an intermediary).
    var hasDuplicateAgents = items
      .GroupBy(p => new { p.InstitutionId, p.Role })
      .Any(group => group.Count() > 1);

    if (hasDuplicateAgents)
      return Result.Failure<IReadOnlyCollection<PaymentAgent>>(
        PaymentErrors.DuplicatePaymentAgents);

    // Exactly one DebtorAgent is required.
    var debtorAgents = items
      .Where(p => p.Role == PaymentAgentRole.DebtorAgent)
      .ToArray();

    if (debtorAgents.Length != 1)
      return Result.Failure<IReadOnlyCollection<PaymentAgent>>(
        PaymentErrors.InvalidDebtorAgentCount);

    // Exactly one CreditorAgent is required.
    var creditorAgents = items
      .Where(p => p.Role == PaymentAgentRole.CreditorAgent)
      .ToArray();

    if (creditorAgents.Length != 1)
      return Result.Failure<IReadOnlyCollection<PaymentAgent>>(
        PaymentErrors.InvalidCreditorAgentCount);

    // DebtorAgent must match the debtor's institution.
    if (debtorAgents[0].InstitutionId != debtor.InstitutionId)
      return Result.Failure<IReadOnlyCollection<PaymentAgent>>(
        PaymentErrors.DebtorAgentMismatch);

    // CreditorAgent must match the creditor's institution.
    if (creditorAgents[0].InstitutionId != creditor.InstitutionId)
      return Result.Failure<IReadOnlyCollection<PaymentAgent>>(
        PaymentErrors.CreditorAgentMismatch);

    return Result.Success<IReadOnlyCollection<PaymentAgent>>(
      Array.AsReadOnly(items));
  }

  private static Result ValidateSenderInstitution(
    InstitutionId senderInstitutionId,
    IReadOnlyCollection<PaymentAgent> agents)
  {
    var senderIsParticipant = agents.Any(
        agent => agent.InstitutionId == senderInstitutionId);

    if (!senderIsParticipant)
        return Result.Failure(
            PaymentErrors.SenderInstitutionNotParticipant);

    return Result.Success();
  }

  private static Result ValidateInitiatedAt(
      DateTimeOffset initiatedAt,
      DateTimeOffset receivedAt)
  {
      if (initiatedAt < receivedAt - MaximumInitiationAge)
          return Result.Failure(PaymentErrors.PaymentExpired);

      if (initiatedAt > receivedAt + FutureInitiationTolerance)
          return Result.Failure(PaymentErrors.InvalidInitiationTime);

      return Result.Success();
  }

  #endregion

  #region Validation lifecycle

  public Result RecordValidationResult(
    ValidationCheckType checkType,
    ValidationOutcome outcome,
    DateTimeOffset checkedAt)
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
      checkedAt
    );

    if (validationResult.IsFailure)
      return Result.Failure(validationResult.Error);

    _validationResults.Add(validationResult.Value);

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
      new PaymentValidationFailedDomainEvent(
        Id,
        failedChecks,
        at)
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

  // PaymentAgents.
  public static readonly Error PaymentAgentRequired = new(
    "Payment.PaymentAgentRequired",
    "PaymentAgents are required."
  );

  public static readonly Error InvalidPaymentAgent = new(
    "Payment.InvalidPaymentAgent",
    "A agent cannot be null."
  );

  public static readonly Error InvalidPaymentAgentRole = new(
    "Payment.InvalidPaymentAgentRole",
    "A agent has an invalid role."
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
    "The debtor agent must match the debtor institution."
  );

  public static readonly Error CreditorAgentMismatch = new(
    "Payment.CreditorAgentMismatch",
    "The creditor agent must match the creditor institution."
  );

  public static readonly Error DuplicatePaymentAgents = new(
    "Payment.DuplicatePaymentAgents",
    "An institution cannot participate more than once with the same role."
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

  public static readonly Error SenderInstitutionNotParticipant = new(
    "Payment.SenderInstitutionNotParticipant",
    "The sender institution must be a payment participant."
  );

  public static readonly Error PaymentExpired = new(
    "Payment.PaymentExpired",
    "The payment initiation timestamp exceeds the maximum allowed age."
  );

  public static readonly Error InvalidInitiationTime = new(
      "Payment.InvalidInitiationTime",
      "The payment initiation timestamp is too far in the future."
  );
}
#endregion