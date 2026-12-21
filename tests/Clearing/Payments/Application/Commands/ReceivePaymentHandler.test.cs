using System.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using OnePlatform.Clearing.Institutions.Domain.ValueObjects;
using OnePlatform.Clearing.Payments.Application;
using OnePlatform.Clearing.Payments.Application.Commands;
using OnePlatform.Clearing.Payments.Application.Errors;
using OnePlatform.Clearing.Payments.Application.Persistence;
using OnePlatform.Clearing.Payments.Application.Telemetry;
using OnePlatform.Clearing.Payments.Application.Validations;
using OnePlatform.Clearing.Payments.Domain.Entities;
using OnePlatform.Clearing.Payments.Domain.Enums;
using OnePlatform.Clearing.Payments.Domain.ValueObjects;
using OnePlatform.Clearing.Shared.Application.Abstractions;
using OnePlatform.Clearing.Shared.Application.Exceptions;
using OnePlatform.Clearing.Shared.Domain.Results;
using OnePlatform.Clearing.Shared.Domain.ValueObjects;

namespace OnePlatform.Clearing.Tests.Payments.Application.Commands;

public sealed class ReceivePaymentHandlerTests
{
    private static readonly DateTimeOffset ReceivedAt =
        new(2026, 12, 15, 12, 0, 0, TimeSpan.Zero);

    private static readonly InstitutionId DebtorInstitutionId =
        InstitutionId.FromGuid(Guid.NewGuid());

    private static readonly InstitutionId CreditorInstitutionId =
        InstitutionId.FromGuid(Guid.NewGuid());

    private readonly IPaymentRepository _payments =
        Substitute.For<IPaymentRepository>();

    private readonly IUnitOfWork _unitOfWork =
        Substitute.For<IUnitOfWork>();

    private readonly TimeProvider _timeProvider =
        new FixedTimeProvider(ReceivedAt);

    private ReceivePaymentHandler CreateSut(
        params IPaymentCheck[] checks)
    {
        return new ReceivePaymentHandler(
            _payments,
            _unitOfWork,
            _timeProvider,
            checks,
            NullLogger<ReceivePaymentHandler>.Instance
        );
    }

    private static Money CreateAmount() =>
        Money.Create(
            10_000,
            Currency.Create("USD").Value
        ).Value;

    private static ReceivePaymentCommand CreateCommand(
        Money? amount = null)
    {
        var debtor = CreateParty(
            DebtorInstitutionId,
            "DEBTOR-001",
            "Debtor Customer"
        );

        var creditor = CreateParty(
            CreditorInstitutionId,
            "CREDITOR-001",
            "Creditor Customer"
        );

        var agents = new[]
        {
            CreateAgent(
                DebtorInstitutionId,
                PaymentAgentRole.DebtorAgent
            ),
            CreateAgent(
                CreditorInstitutionId,
                PaymentAgentRole.CreditorAgent
            )
        };

        return new ReceivePaymentCommand(
            MessageId.Create("MSG-001").Value,
            EndToEndId.Create("E2E-001").Value,
            amount ?? CreateAmount(),
            DebtorInstitutionId,
            debtor,
            creditor,
            agents,
            ReceivedAt.AddMinutes(-5)
        );
    }

    private static PaymentParty CreateParty(
        InstitutionId institutionId,
        string accountNumber,
        string name)
    {
        return PaymentParty.Create(
            AccountNumber.Create(accountNumber).Value,
            Name.Create(name).Value,
            institutionId
        ).Value;
    }

    private static PaymentAgent CreateAgent(
        InstitutionId institutionId,
        PaymentAgentRole role)
    {
        return PaymentAgent.Create(institutionId, role).Value;
    }

    private static IPaymentCheck CreateCheck(
        ValidationCheck type,
        ValidationOutcome outcome)
    {
        var check = Substitute.For<IPaymentCheck>();

        check.Type.Returns(type);

        check.RunAsync(
            Arg.Any<Payment>(),
            Arg.Any<CancellationToken>()
        ).Returns(Task.FromResult(outcome));

        return check;
    }

    private static IPaymentCheck[] CreatePassingChecks()
    {
        return
        [
            CreateCheck(ValidationCheck.Duplicate, ValidationOutcome.Pass),
            CreateCheck(ValidationCheck.Membership, ValidationOutcome.Pass),
            CreateCheck(ValidationCheck.Account, ValidationOutcome.Pass)
        ];
    }

    private static ActivityCapture StartReceivePaymentActivityCapture(
        List<Activity> capturedActivities)
    {
        var listener = new ActivityListener
        {
            ShouldListenTo = source =>
                source.Name == PaymentTelemetry.SourceName,

            Sample = (ref ActivityCreationOptions<ActivityContext> _) =>
                ActivitySamplingResult.AllDataAndRecorded,

            ActivityStopped = activity =>
            {
                if (activity.OperationName == PaymentTelemetry.Activities.ReceivePayment)
                {
                    capturedActivities.Add(activity);
                }
            }
        };

        ActivitySource.AddActivityListener(listener);

        return new ActivityCapture(listener);
    }

    [Fact]
    public async Task Handle_WhenAllChecksPass_ReturnsPaymentIdAndPersistsValidatedPayment()
    {
        // Arrange
        var checks = CreatePassingChecks();
        var sut = CreateSut(checks);

        // Act
        var result = await sut.Handle(
            CreateCommand(),
            CancellationToken.None
        );

        // Assert
        Assert.True(result.IsSuccess);
        Assert.NotEqual(Guid.Empty, result.Value.Value);

        await _payments.Received(1).AddAsync(
            Arg.Is<Payment>(p =>
                p.Id == result.Value &&
                p.Status == PaymentStatus.Validated),
            Arg.Any<CancellationToken>()
        );

        await _unitOfWork.Received(1)
            .SaveChangesAsync(Arg.Any<CancellationToken>());

        foreach (var check in checks)
        {
            await check.Received(1).RunAsync(
                Arg.Is<Payment>(p => p.Id == result.Value),
                Arg.Any<CancellationToken>()
            );
        }
    }

    [Fact]
    public async Task Handle_WhenAValidationCheckFails_ReturnsPaymentIdAndPersistsRejectedPayment()
    {
        // Arrange
        var checks = new[]
        {
            CreateCheck(ValidationCheck.Duplicate, ValidationOutcome.Pass),
            CreateCheck(ValidationCheck.Membership, ValidationOutcome.Fail),
            CreateCheck(ValidationCheck.Account, ValidationOutcome.Pass)
        };

        var sut = CreateSut(checks);

        // Act
        var result = await sut.Handle(
            CreateCommand(),
            CancellationToken.None
        );

        // Assert
        Assert.True(result.IsSuccess);
        Assert.NotEqual(Guid.Empty, result.Value.Value);

        await _payments.Received(1).AddAsync(
            Arg.Is<Payment>(p =>
                p.Id == result.Value &&
                p.Status == PaymentStatus.Rejected),
            Arg.Any<CancellationToken>()
        );

        await _unitOfWork.Received(1)
            .SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenMultipleChecksFail_PersistsRejectedPayment()
    {
        // Arrange
        var checks = new[]
        {
            CreateCheck(ValidationCheck.Duplicate, ValidationOutcome.Pass),
            CreateCheck(ValidationCheck.Membership, ValidationOutcome.Fail),
            CreateCheck(ValidationCheck.Account, ValidationOutcome.Fail)
        };

        var sut = CreateSut(checks);

        // Act
        var result = await sut.Handle(
            CreateCommand(),
            CancellationToken.None
        );

        // Assert
        Assert.True(result.IsSuccess);

        await _payments.Received(1).AddAsync(
            Arg.Is<Payment>(p =>
                p.Id == result.Value &&
                p.Status == PaymentStatus.Rejected),
            Arg.Any<CancellationToken>()
        );

        await _unitOfWork.Received(1)
            .SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenPaymentCheckIsUnavailable_ReturnsCheckUnavailableWithoutPersisting()
    {
        // Arrange
        var failingCheck = Substitute.For<IPaymentCheck>();
        failingCheck.Type.Returns(ValidationCheck.Duplicate);

        failingCheck.RunAsync(
            Arg.Any<Payment>(),
            Arg.Any<CancellationToken>()
        ).Returns(_ => Task.FromException<ValidationOutcome>(
            new PaymentCheckUnavailableException(ValidationCheck.Duplicate)
        ));

        var sut = CreateSut(
            failingCheck,
            CreateCheck(ValidationCheck.Membership, ValidationOutcome.Pass),
            CreateCheck(ValidationCheck.Account, ValidationOutcome.Pass)
        );

        var activities = new List<Activity>();

        // Act
        Result<PaymentId> result;

        using (StartReceivePaymentActivityCapture(activities))
        {
            result = await sut.Handle(
                CreateCommand(),
                CancellationToken.None
            );
        }

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(
            PaymentApplicationErrors.CheckUnavailable(
                ValidationCheck.Duplicate
            ).Code,
            result.Error.Code
        );

        await _payments.DidNotReceiveWithAnyArgs()
            .AddAsync(default!, default);

        await _unitOfWork.DidNotReceiveWithAnyArgs()
            .SaveChangesAsync(default);

        var activity = Assert.Single(activities);

        Assert.Equal(
            ActivityStatusCode.Error,
            activity.Status
        );

        Assert.Contains(
            activity.Events,
            e => e.Name == "exception"
        );
    }

    [Fact]
    public async Task Handle_WhenCheckIsCancelled_PropagatesCancellationWithoutPersisting()
    {
        // Arrange
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        var cancelledCheck = Substitute.For<IPaymentCheck>();
        cancelledCheck.Type.Returns(ValidationCheck.Duplicate);

        cancelledCheck.RunAsync(
            Arg.Any<Payment>(),
            Arg.Any<CancellationToken>()
        ).Returns(_ => Task.FromCanceled<ValidationOutcome>(cts.Token));

        var sut = CreateSut(
            cancelledCheck,
            CreateCheck(ValidationCheck.Membership, ValidationOutcome.Pass),
            CreateCheck(ValidationCheck.Account, ValidationOutcome.Pass)
        );

        var activities = new List<Activity>();

        // Act & Assert
        using (StartReceivePaymentActivityCapture(activities))
        {
            await Assert.ThrowsAnyAsync<OperationCanceledException>(
                () => sut.Handle(CreateCommand(), cts.Token)
            );
        }

        await _payments.DidNotReceiveWithAnyArgs()
            .AddAsync(default!, default);

        await _unitOfWork.DidNotReceiveWithAnyArgs()
            .SaveChangesAsync(default);

        var activity = Assert.Single(activities);

        Assert.Equal(
            ActivityStatusCode.Unset,
            activity.Status
        );

        Assert.DoesNotContain(
            activity.Events,
            e => e.Name == "exception"
        );
    }

    [Fact]
    public async Task Handle_WhenRequiredCheckIsMissing_ReturnsValidationIncomplete()
    {
        // Arrange
        var checks = new[]
        {
            CreateCheck(ValidationCheck.Duplicate, ValidationOutcome.Pass),
            CreateCheck(ValidationCheck.Membership, ValidationOutcome.Pass)
        };

        var sut = CreateSut(checks);

        // Act
        var result = await sut.Handle(
            CreateCommand(),
            CancellationToken.None
        );

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal("Payment.ValidationIncomplete", result.Error.Code);

        await _payments.DidNotReceiveWithAnyArgs()
            .AddAsync(default!, default);

        await _unitOfWork.DidNotReceiveWithAnyArgs()
            .SaveChangesAsync(default);
    }

    [Fact]
    public async Task Handle_WhenCheckTypeIsDuplicated_ReturnsFailureWithoutPersisting()
    {
        // Arrange
        var checks = new[]
        {
            CreateCheck(ValidationCheck.Duplicate, ValidationOutcome.Pass),
            CreateCheck(ValidationCheck.Duplicate, ValidationOutcome.Pass),
            CreateCheck(ValidationCheck.Membership, ValidationOutcome.Pass),
            CreateCheck(ValidationCheck.Account, ValidationOutcome.Pass)
        };

        var sut = CreateSut(checks);

        // Act
        var result = await sut.Handle(
            CreateCommand(),
            CancellationToken.None
        );

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal("Payment.CheckAlreadyRecorded", result.Error.Code);

        await _payments.DidNotReceiveWithAnyArgs()
            .AddAsync(default!, default);

        await _unitOfWork.DidNotReceiveWithAnyArgs()
            .SaveChangesAsync(default);
    }

    [Fact]
    public async Task Handle_WhenUniquePaymentConstraintIsViolated_ReturnsPaymentAlreadyExistsWithPersistenceConflictSource()
    {
        // Arrange
        var sut = CreateSut(CreatePassingChecks());
        var activities = new List<Activity>();

        _unitOfWork.SaveChangesAsync(
            Arg.Any<CancellationToken>()
        ).Returns(_ => Task.FromException<int>(
            new PersistenceConflictException(
                PaymentPersistenceConstraints.UniquePayment,
                new InvalidOperationException("Unique payment constraint violation")
            )
        ));

        // Act
        Result<PaymentId> result;

        using (StartReceivePaymentActivityCapture(activities))
        {
            result = await sut.Handle(
                CreateCommand(),
                CancellationToken.None
            );
        }

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(
            PaymentApplicationErrors.PaymentAlreadyExists,
            result.Error
        );

        await _payments.Received(1)
            .AddAsync(Arg.Any<Payment>(), Arg.Any<CancellationToken>());

        await _unitOfWork.Received(1)
            .SaveChangesAsync(Arg.Any<CancellationToken>());

        var activity = Assert.Single(activities);

        Assert.Equal(
            PaymentTelemetry.Results.Duplicate,
            activity.GetTagItem(PaymentTelemetry.Tags.Result)
        );

        Assert.Equal(
            "persistence_conflict",
            activity.GetTagItem(PaymentTelemetry.Tags.DuplicateSource)
        );
    }

    [Fact]
    public async Task Handle_WhenDifferentPersistenceConflictOccurs_RecordsErrorAndPropagatesException()
    {
        // Arrange
        var sut = CreateSut(CreatePassingChecks());
        var activities = new List<Activity>();

        _unitOfWork.SaveChangesAsync(
            Arg.Any<CancellationToken>()
        ).Returns(_ => Task.FromException<int>(
            new PersistenceConflictException(
                "UX_OtherConstraint",
                new InvalidOperationException("Another constraint violation")
            )
        ));

        // Act
        using (StartReceivePaymentActivityCapture(activities))
        {
            await Assert.ThrowsAsync<PersistenceConflictException>(
                () => sut.Handle(CreateCommand(), CancellationToken.None)
            );
        }

        // Assert
        await _payments.Received(1)
            .AddAsync(Arg.Any<Payment>(), Arg.Any<CancellationToken>());

        await _unitOfWork.Received(1)
            .SaveChangesAsync(Arg.Any<CancellationToken>());

        var activity = Assert.Single(activities);

        Assert.Equal(
            ActivityStatusCode.Error,
            activity.Status
        );

        Assert.Contains(
            activity.Events,
            e => e.Name == "exception"
        );
    }

    [Fact]
    public async Task Handle_WhenPaymentCreationFails_ReturnsDomainErrorWithoutRunningChecks()
    {
        // Arrange
        var checks = CreatePassingChecks();
        var sut = CreateSut(checks);

        var command = CreateCommand() with
        {
            Amount = null!
        };

        // Act
        var result = await sut.Handle(command, CancellationToken.None);

        // Assert
        Assert.True(result.IsFailure);

        foreach (var check in checks)
        {
            await check.DidNotReceiveWithAnyArgs()
                .RunAsync(default!, default);
        }

        await _payments.DidNotReceiveWithAnyArgs()
            .AddAsync(default!, default);

        await _unitOfWork.DidNotReceiveWithAnyArgs()
            .SaveChangesAsync(default);
    }

    [Fact]
    public async Task Handle_WhenPaymentIsDuplicate_StopsAndDoesNotPersistWithCheckSource()
    {
        // Arrange
        var membership = CreateCheck(
            ValidationCheck.Membership,
            ValidationOutcome.Pass
        );

        var account = CreateCheck(
            ValidationCheck.Account,
            ValidationOutcome.Pass
        );

        var duplicate = CreateCheck(
            ValidationCheck.Duplicate,
            ValidationOutcome.Fail
        );

        var sut = CreateSut(membership, account, duplicate);
        var activities = new List<Activity>();

        // Act
        Result<PaymentId> result;

        using (StartReceivePaymentActivityCapture(activities))
        {
            result = await sut.Handle(
                CreateCommand(),
                CancellationToken.None
            );
        }

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(
            PaymentApplicationErrors.PaymentAlreadyExists,
            result.Error
        );

        await membership.DidNotReceiveWithAnyArgs()
            .RunAsync(default!, default);

        await account.DidNotReceiveWithAnyArgs()
            .RunAsync(default!, default);

        await _payments.DidNotReceiveWithAnyArgs()
            .AddAsync(default!, default);

        await _unitOfWork.DidNotReceiveWithAnyArgs()
            .SaveChangesAsync(default);

        var activity = Assert.Single(activities);

        Assert.Equal(
            PaymentTelemetry.Results.Duplicate,
            activity.GetTagItem(PaymentTelemetry.Tags.Result)
        );

        Assert.Equal(
            "check",
            activity.GetTagItem(PaymentTelemetry.Tags.DuplicateSource)
        );
    }

    [Fact]
    public async Task Handle_WhenCheckThrowsUnexpectedException_RecordsErrorAndPropagatesIt()
    {
        // Arrange
        var check = CreateCheck(
            ValidationCheck.Duplicate,
            ValidationOutcome.Pass
        );

        check.RunAsync(
            Arg.Any<Payment>(),
            Arg.Any<CancellationToken>()
        ).Returns(_ => Task.FromException<ValidationOutcome>(
            new InvalidOperationException("Bug")
        ));

        var sut = CreateSut(check);
        var activities = new List<Activity>();

        // Act
        using (StartReceivePaymentActivityCapture(activities))
        {
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => sut.Handle(
                    CreateCommand(),
                    CancellationToken.None
                )
            );
        }

        // Assert
        var activity = Assert.Single(activities);

        Assert.Equal(
            ActivityStatusCode.Error,
            activity.Status
        );

        Assert.Contains(
            activity.Events,
            e => e.Name == "exception"
        );

        await _payments.DidNotReceiveWithAnyArgs()
            .AddAsync(default!, default);

        await _unitOfWork.DidNotReceiveWithAnyArgs()
            .SaveChangesAsync(default);
    }

    private sealed class FixedTimeProvider : TimeProvider
    {
        private readonly DateTimeOffset _utcNow;

        public FixedTimeProvider(DateTimeOffset utcNow)
        {
            _utcNow = utcNow;
        }

        public override DateTimeOffset GetUtcNow() => _utcNow;
    }

    private sealed class ActivityCapture(ActivityListener listener) : IDisposable
    {
        public void Dispose() => listener.Dispose();
    }
}