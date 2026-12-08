using OnePlatform.Clearing.Institutions.Domain.ValueObjects;
using OnePlatform.Clearing.Payments.Domain.Entities;
using OnePlatform.Clearing.Payments.Domain.Enums;
using OnePlatform.Clearing.Payments.Domain.Events;
using OnePlatform.Clearing.Payments.Domain.ValueObjects;
using OnePlatform.Clearing.Shared.Domain.Exceptions;
using OnePlatform.Clearing.Shared.Domain.ValueObjects;

namespace OnePlatform.Clearing.Payments.Domain.Tests;

internal static class PaymentFixtures
{
  public static readonly DateTimeOffset Now =
    new(2026, 12, 7, 12, 0, 0, TimeSpan.Zero);

  // ADAPT: outcome names.
  public const ValidationOutcome Pass = ValidationOutcome.Pass;
  public const ValidationOutcome Fail = ValidationOutcome.Fail;

  public static readonly ValidationCheckType[] AllRequired =
  [
    ValidationCheckType.Schema,
    ValidationCheckType.Sanctions,
    ValidationCheckType.Duplicate,
    ValidationCheckType.Membership
  ];

  public static PaymentParty Party(InstitutionId institutionId) =>
    PaymentParty.Create(AccountNumber.Create("789").Value, Name.Create("Davster").Value, institutionId).Value;

  // ADAPT: how an agent is created.
  public static PaymentAgent Agent(InstitutionId institutionId, PaymentAgentRole role) =>
    PaymentAgent.Create(institutionId, role).Value;

  public static Money Amount() => Money.Create(100, Currency.Create("USD").Value).Value;

  public sealed class Args
  {
    public InstitutionId DebtorBank { get; set; } = InstitutionId.New();
    public InstitutionId CreditorBank { get; set; } = InstitutionId.New();
    public InstitutionId Sender { get; set; } = null!;

    public MessageId MessageId { get; set; } = MessageId.Create("123").Value;
    public EndToEndId EndToEndId { get; set; } = EndToEndId.Create("321").Value;
    public Money? Amount { get; set; } = PaymentFixtures.Amount();

    public PaymentParty? Debtor { get; set; }
    public PaymentParty? Creditor { get; set; }
    public List<PaymentAgent>? Agents { get; set; }

    public DateTimeOffset InitiatedAt { get; set; } = Now;
    public DateTimeOffset ReceivedAt { get; set; } = Now;

    public Args()
    {
      Sender = DebtorBank;
      Debtor = Party(DebtorBank);
      Creditor = Party(CreditorBank);
      Agents =
      [
        Agent(DebtorBank, PaymentAgentRole.DebtorAgent),
        Agent(CreditorBank, PaymentAgentRole.CreditorAgent)
      ];
    }

    public Result<Payment> Receive() =>
      Payment.Receive(
        MessageId, EndToEndId, Amount!, Sender,
        Debtor!, Creditor!, Agents!, InitiatedAt, ReceivedAt);
  }

  public static Payment NewPayment() => new Args().Receive().Value;

  /// <summary>Records every required check as passed at the given time.</summary>
  public static void RecordAll(
    Payment payment,
    DateTimeOffset at,
    params ValidationCheckType[] failing)
  {
    foreach (var check in AllRequired)
    {
      var outcome = failing.Contains(check) ? Fail : Pass;
      Assert.True(payment.RecordValidationResult(check, outcome, at).IsSuccess);
    }
  }
}

// ---------------------------------------------------------------------------
// Payment.Receive
// ---------------------------------------------------------------------------
public class PaymentReceiveTests
{
  private static readonly DateTimeOffset Now = PaymentFixtures.Now;

  [Fact]
  public void Receive_WithValidData_CreatesPendingPayment()
  {
    var result = new PaymentFixtures.Args().Receive();

    Assert.True(result.IsSuccess);
    Assert.Equal(PaymentStatus.Pending, result.Value.Status);
    Assert.Equal(PaymentType.CreditTransfer, result.Value.PaymentType);
  }

  [Fact]
  public void Receive_WithValidData_AddsReceivedStatusEvent()
  {
    var payment = PaymentFixtures.NewPayment();

    var statusEvent = Assert.Single(payment.StatusEvents);
    Assert.Equal(PaymentEventType.Received, statusEvent.EventType);
  }

  [Fact]
  public void Receive_WithValidData_RaisesPaymentReceivedDomainEvent()
  {
    var payment = PaymentFixtures.NewPayment();

    Assert.Single(payment.GetDomainEvents().OfType<PaymentReceivedDomainEvent>());
  }

  [Fact]
  public void Receive_WithoutAmount_Fails()
  {
    var args = new PaymentFixtures.Args { Amount = null };

    Assert.Equal(PaymentErrors.AmountRequired, args.Receive().Error);
  }

  [Fact]
  public void Receive_WithoutDebtor_Fails()
  {
    var args = new PaymentFixtures.Args { Debtor = null };

    Assert.Equal(PaymentErrors.PartyRequired, args.Receive().Error);
  }

  [Fact]
  public void Receive_WithoutCreditor_Fails()
  {
    var args = new PaymentFixtures.Args { Creditor = null };

    Assert.Equal(PaymentErrors.PartyRequired, args.Receive().Error);
  }

  [Fact]
  public void Receive_WhenDebtorAndCreditorShareInstitution_Fails()
  {
    var args = new PaymentFixtures.Args();
    args.Creditor = PaymentFixtures.Party(args.DebtorBank);

    Assert.Equal(PaymentErrors.SameInstitution, args.Receive().Error);
  }

  // --- Initiation time window ---------------------------------------------

  [Fact]
  public void Receive_InitiatedMoreThan24HoursAgo_IsExpired()
  {
    var args = new PaymentFixtures.Args
    {
      InitiatedAt = Now - TimeSpan.FromHours(24) - TimeSpan.FromSeconds(1)
    };

    Assert.Equal(PaymentErrors.PaymentExpired, args.Receive().Error);
  }

  [Fact]
  public void Receive_InitiatedExactly24HoursAgo_IsAccepted()
  {
    var args = new PaymentFixtures.Args
    {
      InitiatedAt = Now - TimeSpan.FromHours(24)
    };

    Assert.True(args.Receive().IsSuccess);
  }

  [Fact]
  public void Receive_InitiatedMoreThan60SecondsInFuture_Fails()
  {
    var args = new PaymentFixtures.Args
    {
      InitiatedAt = Now + TimeSpan.FromSeconds(61)
    };

    Assert.Equal(PaymentErrors.InvalidInitiationTime, args.Receive().Error);
  }

  [Fact]
  public void Receive_InitiatedExactly60SecondsInFuture_IsAccepted()
  {
    var args = new PaymentFixtures.Args
    {
      InitiatedAt = Now + TimeSpan.FromSeconds(60)
    };

    Assert.True(args.Receive().IsSuccess);
  }

  // --- Agents ----------------------------------------------------------------

  [Fact]
  public void Receive_WithFewerThanTwoAgents_Fails()
  {
    var args = new PaymentFixtures.Args();
    args.Agents = [args.Agents![0]];

    Assert.Equal(PaymentErrors.PaymentAgentCount, args.Receive().Error);
  }

  [Fact]
  public void Receive_WithNullAgents_Fails()
  {
    var args = new PaymentFixtures.Args { Agents = null };

    Assert.Equal(PaymentErrors.PaymentAgentRequired, args.Receive().Error);
  }

  [Fact]
  public void Receive_WithoutDebtorAgent_Fails()
  {
    var args = new PaymentFixtures.Args();
    args.Agents =
    [
      PaymentFixtures.Agent(args.CreditorBank, PaymentAgentRole.CreditorAgent),
      PaymentFixtures.Agent(args.CreditorBank, PaymentAgentRole.IntermediaryAgent),
    ];

    Assert.Equal(PaymentErrors.InvalidDebtorAgentCount, args.Receive().Error);
  }

  [Fact]
  public void Receive_WithoutCreditorAgent_Fails()
  {
    var args = new PaymentFixtures.Args();
    args.Agents =
    [
      PaymentFixtures.Agent(args.DebtorBank, PaymentAgentRole.DebtorAgent),
      PaymentFixtures.Agent(args.DebtorBank, PaymentAgentRole.IntermediaryAgent),
    ];

    Assert.Equal(PaymentErrors.InvalidCreditorAgentCount, args.Receive().Error);
  }

  [Fact]
  public void Receive_WhenDebtorAgentDoesNotMatchDebtorInstitution_Fails()
  {
    var args = new PaymentFixtures.Args();
    args.Agents =
    [
      PaymentFixtures.Agent(InstitutionId.New(), PaymentAgentRole.DebtorAgent),
      PaymentFixtures.Agent(args.CreditorBank, PaymentAgentRole.CreditorAgent)
    ];
    args.Sender = args.CreditorBank; // keep the sender valid

    Assert.Equal(PaymentErrors.DebtorAgentMismatch, args.Receive().Error);
  }

  [Fact]
  public void Receive_WhenCreditorAgentDoesNotMatchCreditorInstitution_Fails()
  {
    var args = new PaymentFixtures.Args();
    args.Agents =
    [
      PaymentFixtures.Agent(args.DebtorBank, PaymentAgentRole.DebtorAgent),
      PaymentFixtures.Agent(InstitutionId.New(), PaymentAgentRole.CreditorAgent)
    ];

    Assert.Equal(PaymentErrors.CreditorAgentMismatch, args.Receive().Error);
  }

  [Fact]
  public void Receive_WithSameInstitutionAndRoleTwice_Fails()
  {
    var args = new PaymentFixtures.Args();
    var intermediary = InstitutionId.New();
    args.Agents!.Add(PaymentFixtures.Agent(intermediary, PaymentAgentRole.CreditorAgent));
    args.Agents.Add(PaymentFixtures.Agent(intermediary, PaymentAgentRole.CreditorAgent));

    Assert.Equal(PaymentErrors.DuplicatePaymentAgents, args.Receive().Error);
  }

  [Fact]
  public void Receive_WhenSenderIsNotAParticipant_Fails()
  {
    var args = new PaymentFixtures.Args { Sender = InstitutionId.New() };

    Assert.Equal(
      PaymentErrors.SenderInstitutionNotParticipant,
      args.Receive().Error);
  }

  [Fact]
  public void Receive_CopiesAgents_SoLaterChangesToTheListHaveNoEffect()
  {
    var args = new PaymentFixtures.Args();
    var payment = args.Receive().Value;

    args.Agents!.Clear();

    Assert.Equal(2, payment.Agents.Count);
  }
}

// ---------------------------------------------------------------------------
// Payment.RecordValidationResult
// ---------------------------------------------------------------------------
public class PaymentRecordValidationTests
{
  private static readonly DateTimeOffset Now = PaymentFixtures.Now;

  [Fact]
  public void Record_RequiredCheck_StoresResultAndRaisesEvent()
  {
    var payment = PaymentFixtures.NewPayment();

    var result = payment.RecordValidationResult(
      ValidationCheckType.Schema, PaymentFixtures.Pass, Now);

    Assert.True(result.IsSuccess);
    Assert.Single(payment.ValidationResults);
    Assert.Single(payment.GetDomainEvents().OfType<PaymentRecordedValidationDomainEvent>());
  }

  [Fact]
  public void Record_UndefinedCheckType_Fails()
  {
    var payment = PaymentFixtures.NewPayment();

    var result = payment.RecordValidationResult(
      (ValidationCheckType)999, PaymentFixtures.Pass, Now);

    Assert.Equal(PaymentErrors.InvalidCheckType, result.Error);
  }

  [Fact]
  public void Record_CheckThatIsNotRequired_Fails()
  {
    // Only meaningful if your enum has a value outside the four required.
    var optional = Enum.GetValues<ValidationCheckType>()
      .Except(PaymentFixtures.AllRequired)
      .Cast<ValidationCheckType?>()
      .FirstOrDefault();

    if (optional is null)
      return; // nothing to test with the current enum

    var payment = PaymentFixtures.NewPayment();

    var result = payment.RecordValidationResult(
      optional.Value, PaymentFixtures.Pass, Now);

    Assert.Equal(PaymentErrors.CheckNotRequired, result.Error);
    Assert.Empty(payment.ValidationResults);
  }

  [Fact]
  public void Record_UndefinedOutcome_Fails()
  {
    var payment = PaymentFixtures.NewPayment();

    var result = payment.RecordValidationResult(
      ValidationCheckType.Schema, (ValidationOutcome)999, Now);

    Assert.Equal(PaymentErrors.InvalidOutcome, result.Error);
  }

  [Fact]
  public void Record_SameCheckTwice_Fails()
  {
    var payment = PaymentFixtures.NewPayment();
    payment.RecordValidationResult(
      ValidationCheckType.Schema, PaymentFixtures.Pass, Now);

    var second = payment.RecordValidationResult(
      ValidationCheckType.Schema, PaymentFixtures.Pass, Now);

    Assert.Equal(PaymentErrors.CheckAlreadyRecorded, second.Error);
    Assert.Single(payment.ValidationResults);
  }

  [Fact]
  public void Record_BeforeReceivedAt_Fails()
  {
    var payment = PaymentFixtures.NewPayment();

    var result = payment.RecordValidationResult(
      ValidationCheckType.Schema,
      PaymentFixtures.Pass,
      Now - TimeSpan.FromSeconds(1));

    Assert.Equal(PaymentErrors.TimestampBeforeReceived, result.Error);
    Assert.Empty(payment.ValidationResults);
  }

  [Fact]
  public void Record_ExactlyAtReceivedAt_IsAccepted()
  {
    var payment = PaymentFixtures.NewPayment();

    var result = payment.RecordValidationResult(
      ValidationCheckType.Schema, PaymentFixtures.Pass, Now);

    Assert.True(result.IsSuccess);
  }

  [Fact]
  public void Record_ChecksInAnyOrder_AreAccepted()
  {
    var payment = PaymentFixtures.NewPayment();

    // A later check is recorded first, then an earlier one.
    var late = payment.RecordValidationResult(
      ValidationCheckType.Sanctions, PaymentFixtures.Pass, Now.AddSeconds(10));
    var early = payment.RecordValidationResult(
      ValidationCheckType.Schema, PaymentFixtures.Pass, Now.AddSeconds(1));

    Assert.True(late.IsSuccess);
    Assert.True(early.IsSuccess);
  }

  [Fact]
  public void Record_AfterPaymentIsDecided_Fails()
  {
    var payment = PaymentFixtures.NewPayment();
    PaymentFixtures.RecordAll(payment, Now);
    payment.CompleteValidation(Now);

    var result = payment.RecordValidationResult(
      ValidationCheckType.Schema, PaymentFixtures.Pass, Now);

    Assert.Equal(PaymentErrors.NotPending, result.Error);
  }
}

// ---------------------------------------------------------------------------
// Payment.CompleteValidation
// ---------------------------------------------------------------------------
public class PaymentCompleteValidationTests
{
  private static readonly DateTimeOffset Now = PaymentFixtures.Now;

  [Fact]
  public void Complete_WithMissingChecks_Fails()
  {
    var payment = PaymentFixtures.NewPayment();
    payment.RecordValidationResult(
      ValidationCheckType.Schema, PaymentFixtures.Pass, Now);

    var result = payment.CompleteValidation(Now);

    Assert.Equal(PaymentErrors.ValidationIncomplete, result.Error);
    Assert.Equal(PaymentStatus.Pending, payment.Status);
  }

  [Fact]
  public void Complete_WhenAllChecksPass_ValidatesPayment()
  {
    var payment = PaymentFixtures.NewPayment();
    PaymentFixtures.RecordAll(payment, Now);

    var result = payment.CompleteValidation(Now);

    Assert.True(result.IsSuccess);
    Assert.Equal(PaymentStatus.Validated, payment.Status);
    Assert.Equal(PaymentEventType.Validated, payment.StatusEvents.Last().EventType);
    Assert.Single(payment.GetDomainEvents().OfType<PaymentValidationCompletedDomainEvent>());
  }

  [Fact]
  public void Complete_WhenOneCheckFails_RejectsPayment()
  {
    var payment = PaymentFixtures.NewPayment();
    PaymentFixtures.RecordAll(payment, Now, ValidationCheckType.Sanctions);

    var result = payment.CompleteValidation(Now);

    Assert.True(result.IsSuccess); // the operation worked; the payment is rejected
    Assert.Equal(PaymentStatus.Rejected, payment.Status);
    Assert.Equal(PaymentEventType.Rejected, payment.StatusEvents.Last().EventType);
  }

  [Fact]
  public void Complete_WhenChecksFail_RaisesFailedEventWithAllFailedChecks()
  {
    var payment = PaymentFixtures.NewPayment();
    PaymentFixtures.RecordAll(
      payment, Now, ValidationCheckType.Sanctions, ValidationCheckType.Duplicate);

    payment.CompleteValidation(Now);

    var failedEvent = Assert.Single(
      payment.GetDomainEvents().OfType<PaymentValidationFailedDomainEvent>());
    Assert.Equal(2, failedEvent.FailedChecks.Count());
    Assert.Contains(ValidationCheckType.Sanctions, failedEvent.FailedChecks);
    Assert.Contains(ValidationCheckType.Duplicate, failedEvent.FailedChecks);
  }

  [Fact]
  public void Complete_WhenRejected_StoresStructuredReasonInStatusEvent()
  {
    var payment = PaymentFixtures.NewPayment();
    PaymentFixtures.RecordAll(
      payment, Now, ValidationCheckType.Sanctions, ValidationCheckType.Duplicate);

    payment.CompleteValidation(Now);

    var details = payment.StatusEvents.Last().Details;
    Assert.StartsWith("VALIDATION_FAILED:", details);
    Assert.Contains("Sanctions", details);
    Assert.Contains("Duplicate", details);
  }

  [Fact]
  public void Complete_BeforeLastRecordedCheck_Fails()
  {
    var payment = PaymentFixtures.NewPayment();
    PaymentFixtures.RecordAll(payment, Now.AddSeconds(10));

    var result = payment.CompleteValidation(Now.AddSeconds(5));

    Assert.Equal(PaymentErrors.CompletionBeforeChecks, result.Error);
    Assert.Equal(PaymentStatus.Pending, payment.Status);
  }

  [Fact]
  public void Complete_ExactlyAtLastRecordedCheck_IsAccepted()
  {
    var payment = PaymentFixtures.NewPayment();
    PaymentFixtures.RecordAll(payment, Now.AddSeconds(10));

    var result = payment.CompleteValidation(Now.AddSeconds(10));

    Assert.True(result.IsSuccess);
  }

  [Fact]
  public void Complete_CalledTwice_SecondCallFailsAndNothingChanges()
  {
    var payment = PaymentFixtures.NewPayment();
    PaymentFixtures.RecordAll(payment, Now);
    payment.CompleteValidation(Now);
    var eventCount = payment.StatusEvents.Count;

    var second = payment.CompleteValidation(Now);

    Assert.Equal(PaymentErrors.NotPending, second.Error);
    Assert.Equal(PaymentStatus.Validated, payment.Status);
    Assert.Equal(eventCount, payment.StatusEvents.Count);
  }
}

// ---------------------------------------------------------------------------
// RejectionReason
// ---------------------------------------------------------------------------
public class RejectionReasonTests
{
  [Fact]
  public void FromFailedChecks_RemovesDuplicates()
  {
    var reason = RejectionReason.FromFailedChecks(
    [
      ValidationCheckType.Sanctions,
      ValidationCheckType.Sanctions
    ]);

    Assert.Single(reason.FailedChecks);
  }

  [Fact]
  public void ToDetails_StartsWithStableCodeFollowedByChecks()
  {
    var reason = RejectionReason.FromFailedChecks([ValidationCheckType.Sanctions]);

    Assert.Equal("VALIDATION_FAILED: Sanctions", reason.ToDetails());
  }
}