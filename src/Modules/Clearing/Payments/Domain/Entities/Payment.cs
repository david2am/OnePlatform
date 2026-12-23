using System.Collections.Frozen;
using OnePlatform.Clearing.Institutions.Domain.ValueObjects;
using OnePlatform.Clearing.Payments.Domain.Enums;
using OnePlatform.Clearing.Payments.Domain.Events;
using OnePlatform.Clearing.Payments.Domain.ValueObjects;
using OnePlatform.Clearing.Shared.Domain.Entities;
using OnePlatform.Clearing.Shared.Domain.Results;
using OnePlatform.Clearing.Shared.Domain.ValueObjects;

namespace OnePlatform.Clearing.Payments.Domain.Entities;

public sealed class Payment : AggregateRoot<PaymentId>
{
  private static readonly TimeSpan MaximumInitiationAge =
    TimeSpan.FromHours(24);

  private static readonly TimeSpan FutureInitiationTolerance =
    TimeSpan.FromSeconds(60);

  // Immutable: neither the reference nor the elements can be changed.
  private static readonly FrozenSet<ValidationCheck> RequiredChecks =
    new[]
    {
      ValidationCheck.Duplicate,
      ValidationCheck.Membership,
      ValidationCheck.Account
    }.ToFrozenSet();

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
  public IReadOnlyCollection<ValidationResult> ValidationResults =>
    _validationResults.AsReadOnly();

  private readonly List<StatusEvent> _statusEvents = [];
  public IReadOnlyCollection<StatusEvent> StatusEvents =>
    _statusEvents.AsReadOnly();

  // Optimistic concurrency token (configure with IsRowVersion() in EF).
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

    var initiationTimeValidation = ValidateInitiatedAt(initiatedAt, receivedAt);

    if (initiationTimeValidation.IsFailure)
      return Result.Failure<Payment>(initiationTimeValidation.Error);

    var partiesValidation = ValidateParties(debtor, creditor);

    if (partiesValidation.IsFailure)
      return Result.Failure<Payment>(partiesValidation.Error);

    var agentsValidation = ValidateAgents(agents, debtor, creditor);

    if (agentsValidation.IsFailure)
      return Result.Failure<Payment>(agentsValidation.Error);

    // Use the validated snapshot, not the original collection.
    var paymentAgents = agentsValidation.Value;

    // The sender must be one of the payment's agents.
    var senderValidation = ValidateSenderInstitution(
      senderInstitutionId,
      paymentAgents);

    if (senderValidation.IsFailure)
      return Result.Failure<Payment>(senderValidation.Error);

    var paymentId = PaymentId.New();

    var receivedEvent = StatusEvent.Create(
      paymentId,
      PaymentEventType.Received,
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
      paymentAgents,
      initiatedAt,
      receivedAt
    );

    payment._statusEvents.Add(receivedEvent.Value);

    payment.RaiseDomainEvent(
      new PaymentReceivedDomainEvent(
        paymentId,
        PaymentEventType.Received,
        initiatedAt,
        receivedAt,
        null));

    return Result.Success(payment);
  }

  #endregion

  #region Initial validation

  private static Result ValidateParties(
    PaymentParty debtor,
    PaymentParty creditor)
  {
    // Debtor and creditor must belong to different institutions.
    if (debtor.InstitutionId == creditor.InstitutionId)
      return Result.Failure(PaymentErrors.SameInstitution);

    return Result.Success();
  }

  private static Result<IReadOnlyCollection<PaymentAgent>> ValidateAgents(
    IReadOnlyCollection<PaymentAgent> agents,
    PaymentParty debtor,
    PaymentParty creditor)
  {
    if (agents is null)
      return Result.Failure<IReadOnlyCollection<PaymentAgent>>(
        PaymentErrors.PaymentAgentRequired);

    // At least a debtor agent and a creditor agent are needed.
    if (agents.Count < 2)
      return Result.Failure<IReadOnlyCollection<PaymentAgent>>(
        PaymentErrors.PaymentAgentCount);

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
    var hasDuplicateAgents = items
      .GroupBy(p => (p.InstitutionId, p.Role))
      .Any(group => group.Count() > 1);

    if (hasDuplicateAgents)
      return Result.Failure<IReadOnlyCollection<PaymentAgent>>(
        PaymentErrors.DuplicatePaymentAgents);

    // Exactly one DebtorAgent, matching the debtor's institution.
    var debtorAgents = items
      .Where(p => p.Role == PaymentAgentRole.DebtorAgent)
      .ToArray();

    if (debtorAgents.Length != 1)
      return Result.Failure<IReadOnlyCollection<PaymentAgent>>(
        PaymentErrors.InvalidDebtorAgentCount);

    if (debtorAgents[0].InstitutionId != debtor.InstitutionId)
      return Result.Failure<IReadOnlyCollection<PaymentAgent>>(
        PaymentErrors.DebtorAgentMismatch);

    // Exactly one CreditorAgent, matching the creditor's institution.
    var creditorAgents = items
      .Where(p => p.Role == PaymentAgentRole.CreditorAgent)
      .ToArray();

    if (creditorAgents.Length != 1)
      return Result.Failure<IReadOnlyCollection<PaymentAgent>>(
        PaymentErrors.InvalidCreditorAgentCount);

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

    return senderIsParticipant
      ? Result.Success()
      : Result.Failure(PaymentErrors.SenderInstitutionNotParticipant);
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
    ValidationCheck checkType,
    ValidationOutcome outcome,
    DateTimeOffset checkedAt)
  {
    if (!Enum.IsDefined(checkType))
      return Result.Failure(PaymentErrors.InvalidCheckType);

    // Only required checks are accepted, so nothing is stored and ignored.
    if (!RequiredChecks.Contains(checkType))
      return Result.Failure(PaymentErrors.CheckNotRequired);

    if (!Enum.IsDefined(outcome))
      return Result.Failure(PaymentErrors.InvalidOutcome);

    if (Status != PaymentStatus.Pending)
      return Result.Failure(PaymentErrors.NotPending);

    if (_validationResults.Any(v => v.CheckType == checkType))
      return Result.Failure(PaymentErrors.CheckAlreadyRecorded);

    // Checks may arrive in any order, but never before the payment existed.
    if (checkedAt < ReceivedAt)
      return Result.Failure(PaymentErrors.TimestampBeforeReceived);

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

    // The decision cannot be older than the checks it is based on.
    // (All required checks exist here, so the list is never empty.)
    var lastCheckAt = _validationResults.Max(result => result.CheckedAt);

    if (at < lastCheckAt)
      return Result.Failure(PaymentErrors.CompletionBeforeChecks);

    var failedChecks = _validationResults
      .Where(result => !result.Passed)
      .Select(result => result.CheckType)
      .ToArray();

    return failedChecks.Length == 0
      ? Approve(at)
      : Reject(failedChecks, at);
  }

  private Result Approve(DateTimeOffset at)
  {
    var transition = ChangeStatusTo(
      PaymentStatus.Validated,
      PaymentEventType.Validated,
      at
    );

    if (transition.IsFailure)
      return transition;

    RaiseDomainEvent(
      new PaymentApprovedDomainEvent(Id, at));

    return Result.Success();
  }

  private Result Reject(ValidationCheck[] failedChecks, DateTimeOffset at)
  {
    var reason = RejectionReason.FromFailedChecks(failedChecks);

    var transition = ChangeStatusTo(
      PaymentStatus.Rejected,
      PaymentEventType.Rejected,
      at,
      reason.ToDetails()
    );

    if (transition.IsFailure)
      return transition;

    RaiseDomainEvent(
      new PaymentRejectedDomainEvent(Id, failedChecks, at)
    );

    return Result.Success();
  }

  #endregion

  #region State transitions

  private static bool CanTransition(
    PaymentStatus current,
    PaymentStatus next) =>
    (current, next) switch
    {
      (PaymentStatus.Pending, PaymentStatus.Validated) => true,
      (PaymentStatus.Pending, PaymentStatus.Rejected) => true,

      // Handled by other processes (settlement, finality, returns):
      // (PaymentStatus.Validated, PaymentStatus.Settled) => true,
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

    var statusEvent = StatusEvent.Create(Id, eventType, at, details);

    if (statusEvent.IsFailure)
      return Result.Failure(statusEvent.Error);

    // Mutate only after all validations and event creation succeed.
    Status = next;
    _statusEvents.Add(statusEvent.Value);

    return Result.Success();
  }

}

#endregion


public static class PaymentErrors
{
    // Required arguments.
    public static readonly Error MessageIdRequired = new(
        "Payment.MessageIdRequired",
        "Message Id is required.",
        ErrorType.Validation);

    public static readonly Error EndToEndIdRequired = new(
        "Payment.EndToEndIdRequired",
        "End-to-End ID is required.",
        ErrorType.Validation);

    public static readonly Error AmountRequired = new(
        "Payment.AmountRequired",
        "Amount is required.",
        ErrorType.Validation);

    public static readonly Error SenderInstitutionRequired = new(
        "Payment.SenderInstitutionRequired",
        "Sender institution ID is required.",
        ErrorType.Validation);

    public static readonly Error PartyRequired = new(
        "Payment.PartyRequired",
        "Party is required.",
        ErrorType.Validation);

    // Parties.
    public static readonly Error SameInstitution = new(
        "Payment.SameInstitution",
        "Debtor and creditor cannot belong to the same institution.",
        ErrorType.Validation);

    // Payment agents.
    public static readonly Error PaymentAgentRequired = new(
        "Payment.PaymentAgentRequired",
        "Payment agents are required.",
        ErrorType.Validation);

    public static readonly Error PaymentAgentCount = new(
        "Payment.PaymentAgentCount",
        "We need at least 2 agents.",
        ErrorType.Validation);

    public static readonly Error InvalidPaymentAgent = new(
        "Payment.InvalidPaymentAgent",
        "An agent cannot be null.",
        ErrorType.Validation);

    public static readonly Error InvalidPaymentAgentRole = new(
        "Payment.InvalidPaymentAgentRole",
        "An agent has an invalid role.",
        ErrorType.Validation);

    public static readonly Error InvalidDebtorAgentCount = new(
        "Payment.InvalidDebtorAgentCount",
        "A payment must have exactly one debtor agent.",
        ErrorType.Validation);

    public static readonly Error InvalidCreditorAgentCount = new(
        "Payment.InvalidCreditorAgentCount",
        "A payment must have exactly one creditor agent.",
        ErrorType.Validation);

    public static readonly Error DebtorAgentMismatch = new(
        "Payment.DebtorAgentMismatch",
        "The debtor agent must match the debtor institution.",
        ErrorType.Validation);

    public static readonly Error CreditorAgentMismatch = new(
        "Payment.CreditorAgentMismatch",
        "The creditor agent must match the creditor institution.",
        ErrorType.Validation);

    public static readonly Error DuplicatePaymentAgents = new(
        "Payment.DuplicatePaymentAgents",
        "An institution cannot participate more than once with the same role.",
        ErrorType.Validation);

    public static readonly Error SenderInstitutionNotParticipant = new(
        "Payment.SenderInstitutionNotParticipant",
        "The sender institution must be a payment participant.",
        ErrorType.Validation);

    // Initiation time.
    public static readonly Error PaymentExpired = new(
        "Payment.PaymentExpired",
        "The payment initiation timestamp exceeds the maximum allowed age.",
        ErrorType.Validation);

    public static readonly Error InvalidInitiationTime = new(
        "Payment.InvalidInitiationTime",
        "The payment initiation timestamp is too far in the future.",
        ErrorType.Validation);

    // Validation lifecycle.
    public static readonly Error InvalidCheckType = new(
        "Payment.InvalidCheckType",
        "Validation check type is not valid.",
        ErrorType.Validation);

    public static readonly Error CheckNotRequired = new(
        "Payment.CheckNotRequired",
        "This validation check is not part of the required checks.",
        ErrorType.Validation);

    public static readonly Error InvalidOutcome = new(
        "Payment.InvalidOutcome",
        "Validation outcome is not valid.",
        ErrorType.Validation);

    public static readonly Error NotPending = new(
        "Payment.NotPending",
        "The payment is not pending.",
        ErrorType.Conflict);

    public static readonly Error CheckAlreadyRecorded = new(
        "Payment.CheckAlreadyRecorded",
        "This validation check was already recorded.",
        ErrorType.Conflict);

    public static readonly Error ValidationIncomplete = new(
        "Payment.ValidationIncomplete",
        "All validation checks must be recorded first.",
        ErrorType.Conflict);

    public static readonly Error TimestampBeforeReceived = new(
        "Payment.TimestampBeforeReceived",
        "A validation check cannot be recorded before the payment was received.",
        ErrorType.Validation);

    public static readonly Error CompletionBeforeChecks = new(
        "Payment.CompletionBeforeChecks",
        "Validation cannot be completed before its last recorded check.",
        ErrorType.Validation);

    // State transitions.
    public static readonly Error InvalidTransition = new(
        "Payment.InvalidTransition",
        "This status change is not allowed.",
        ErrorType.Conflict);
}
