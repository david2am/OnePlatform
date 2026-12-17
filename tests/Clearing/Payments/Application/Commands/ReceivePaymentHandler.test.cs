
using NSubstitute;
using OnePlatform.Clearing.Institutions.Domain.ValueObjects;
using OnePlatform.Clearing.Payments.Application;
using OnePlatform.Clearing.Payments.Application.Commands;
using OnePlatform.Clearing.Payments.Application.Errors;
using OnePlatform.Clearing.Payments.Application.Persistence;
using OnePlatform.Clearing.Payments.Application.Validations;
using OnePlatform.Clearing.Payments.Domain.Entities;
using OnePlatform.Clearing.Payments.Domain.Enums;
using OnePlatform.Clearing.Payments.Domain.ValueObjects;
using OnePlatform.Clearing.Shared.Application.Abstractions;
using OnePlatform.Clearing.Shared.Application.Exceptions;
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
            checks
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
            CreateCheck(ValidationCheck.Duplicate, ValidationOutcome.Fail),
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
            CreateCheck(ValidationCheck.Duplicate, ValidationOutcome.Fail),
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
    public async Task Handle_WhenCheckThrowsException_ReturnsCheckUnavailableWithoutPersisting()
    {
        // Arrange
        var failingCheck = Substitute.For<IPaymentCheck>();
        failingCheck.Type.Returns(ValidationCheck.Duplicate);

        failingCheck.RunAsync(
            Arg.Any<Payment>(),
            Arg.Any<CancellationToken>()
        ).Returns(_ => Task.FromException<ValidationOutcome>(
            new InvalidOperationException("Database unavailable")
        ));

        var sut = CreateSut(
            failingCheck,
            CreateCheck(ValidationCheck.Membership, ValidationOutcome.Pass),
            CreateCheck(ValidationCheck.Account, ValidationOutcome.Pass)
        );

        // Act
        var result = await sut.Handle(
            CreateCommand(),
            CancellationToken.None
        );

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

        // Act & Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => sut.Handle(CreateCommand(), cts.Token)
        );

        await _payments.DidNotReceiveWithAnyArgs()
            .AddAsync(default!, default);

        await _unitOfWork.DidNotReceiveWithAnyArgs()
            .SaveChangesAsync(default);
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
    public async Task Handle_WhenUniquePaymentConstraintIsViolated_ReturnsPaymentAlreadyExists()
    {
        // Arrange
        var sut = CreateSut(CreatePassingChecks());

        _unitOfWork.SaveChangesAsync(
            Arg.Any<CancellationToken>()
        ).Returns(_ => Task.FromException<int>(
            new PersistenceConflictException(
                PaymentPersistenceConstraints.UniquePayment,
                new InvalidOperationException("Unique constraint violation")
            )
        ));

        // Act
        var result = await sut.Handle(
            CreateCommand(),
            CancellationToken.None
        );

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
    }

    [Fact]
    public async Task Handle_WhenDifferentPersistenceConflictOccurs_PropagatesException()
    {
        // Arrange
        var sut = CreateSut(CreatePassingChecks());

        _unitOfWork.SaveChangesAsync(
            Arg.Any<CancellationToken>()
        ).Returns(_ => Task.FromException<int>(
            new PersistenceConflictException(
                "UX_OtherConstraint",
                new InvalidOperationException("Another constraint violation")
            )
        ));

        // Act & Assert
        await Assert.ThrowsAsync<PersistenceConflictException>(
            () => sut.Handle(CreateCommand(), CancellationToken.None)
        );

        await _payments.Received(1)
            .AddAsync(Arg.Any<Payment>(), Arg.Any<CancellationToken>());

        await _unitOfWork.Received(1)
            .SaveChangesAsync(Arg.Any<CancellationToken>());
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

    private sealed class FixedTimeProvider : TimeProvider
    {
        private readonly DateTimeOffset _utcNow;

        public FixedTimeProvider(DateTimeOffset utcNow)
        {
            _utcNow = utcNow;
        }

        public override DateTimeOffset GetUtcNow() => _utcNow;
    }
}
