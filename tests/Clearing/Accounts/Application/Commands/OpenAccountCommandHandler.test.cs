using Microsoft.Extensions.Logging;
using NSubstitute;

using OnePlatform.Clearing.Accounts.Application;
using OnePlatform.Clearing.Accounts.Application.Abstractions;
using OnePlatform.Clearing.Accounts.Application.Commands;
using OnePlatform.Clearing.Accounts.Application.Errors;
using OnePlatform.Clearing.Accounts.Application.Exceptions;
using OnePlatform.Clearing.Accounts.Application.Persistence;
using OnePlatform.Clearing.Accounts.Domain.Entities;
using OnePlatform.Clearing.Institutions.Domain.ValueObjects;
using OnePlatform.Clearing.Shared.Application.Abstractions;
using OnePlatform.Clearing.Shared.Application.Exceptions;
using OnePlatform.Clearing.Shared.Domain.ValueObjects;

namespace OnePlatform.Clearing.Tests.Accounts.Application.Commands;

public sealed class OpenAccountCommandHandlerTests
{
    private readonly IAccountRepository _accounts =
        Substitute.For<IAccountRepository>();

    private readonly IInstitutionEligibilityProvider _eligibility =
        Substitute.For<IInstitutionEligibilityProvider>();

    private readonly IUnitOfWork _unitOfWork =
        Substitute.For<IUnitOfWork>();

    private readonly ILogger<OpenAccountCommandHandler> _logger =
        Substitute.For<ILogger<OpenAccountCommandHandler>>();

    private static readonly DateTimeOffset Now =
        new(2026, 12, 14, 15, 0, 0, TimeSpan.Zero);

    private readonly FixedTimeProvider _timeProvider = new(Now);

    private readonly InstitutionId _institutionId =
        InstitutionId.FromGuid(Guid.NewGuid());

    private readonly Currency _currency =
        Currency.Create("USD").Value;

    private OpenAccountCommandHandler CreateSut() =>
        new(
            _accounts,
            _eligibility,
            _unitOfWork,
            _timeProvider,
            _logger
        );

    private OpenAccountCommand CreateCommand() =>
        new(_institutionId, _currency);

    // ---------- INSTITUTION ELIGIBILITY ----------

    [Fact]
    public async Task Handle_WhenInstitutionDoesNotExist_ReturnsInstitutionNotFound()
    {
        // Arrange
        var command = CreateCommand();

        _eligibility
            .GetEligibilityAsync(_institutionId, Arg.Any<CancellationToken>())
            .Returns(InstitutionEligibility.NotFound);

        // Act
        var result = await CreateSut().Handle(command, CancellationToken.None);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(AccountApplicationErrors.InstitutionNotFound, result.Error);

        await _eligibility.Received(1)
            .GetEligibilityAsync(_institutionId, Arg.Any<CancellationToken>());

        await _accounts.DidNotReceiveWithAnyArgs()
            .ExistsAsync(default!, default!, default);

        await _accounts.DidNotReceiveWithAnyArgs()
            .AddAsync(default!, default);

        await _unitOfWork.DidNotReceiveWithAnyArgs()
            .SaveChangesAsync(default);
    }

    [Fact]
    public async Task Handle_WhenInstitutionIsNotEligible_ReturnsInstitutionNotEligible()
    {
        // Arrange
        var command = CreateCommand();

        _eligibility
            .GetEligibilityAsync(_institutionId, Arg.Any<CancellationToken>())
            .Returns(InstitutionEligibility.NotEligible);

        // Act
        var result = await CreateSut().Handle(command, CancellationToken.None);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(AccountApplicationErrors.InstitutionNotEligible, result.Error);

        await _accounts.DidNotReceiveWithAnyArgs()
            .ExistsAsync(default!, default!, default);

        await _accounts.DidNotReceiveWithAnyArgs()
            .AddAsync(default!, default);

        await _unitOfWork.DidNotReceiveWithAnyArgs()
            .SaveChangesAsync(default);
    }

    // ---------- DEPENDENCY UNAVAILABLE ----------

    [Fact]
    public async Task Handle_WhenInstitutionEligibilityDependencyIsUnavailable_ReturnsDependencyUnavailable()
    {
        // Arrange
        var command = CreateCommand();

        var exception = new AccountDependencyUnavailableException(
            "Institution eligibility dependency is unavailable."
        );

        _eligibility
            .GetEligibilityAsync(
                _institutionId,
                Arg.Any<CancellationToken>()
            )
            .Returns(_ => Task.FromException<InstitutionEligibility>(exception));

        // Act
        var result = await CreateSut().Handle(
            command,
            CancellationToken.None
        );

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(AccountApplicationErrors.DependencyUnavailable, result.Error);

        await _accounts.DidNotReceiveWithAnyArgs()
            .ExistsAsync(default!, default!, default);

        await _accounts.DidNotReceiveWithAnyArgs()
            .AddAsync(default!, default);

        await _unitOfWork.DidNotReceiveWithAnyArgs()
            .SaveChangesAsync(default);
    }

    [Fact]
    public async Task Handle_WhenAccountRepositoryIsUnavailable_ReturnsDependencyUnavailable()
    {
        // Arrange
        var command = CreateCommand();

        _eligibility
            .GetEligibilityAsync(_institutionId, Arg.Any<CancellationToken>())
            .Returns(InstitutionEligibility.Eligible);

        var exception = new AccountDependencyUnavailableException(
            "Account repository is unavailable."
        );

        _accounts
            .ExistsAsync(
                _institutionId,
                _currency,
                Arg.Any<CancellationToken>()
            )
            .Returns(_ => Task.FromException<bool>(exception));

        // Act
        var result = await CreateSut().Handle(
            command,
            CancellationToken.None
        );

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(AccountApplicationErrors.DependencyUnavailable, result.Error);

        await _accounts.DidNotReceiveWithAnyArgs()
            .AddAsync(default!, default);

        await _unitOfWork.DidNotReceiveWithAnyArgs()
            .SaveChangesAsync(default);
    }

    // ---------- ACCOUNT UNIQUENESS ----------

    [Fact]
    public async Task Handle_WhenAccountAlreadyExists_ReturnsAccountAlreadyExists()
    {
        // Arrange
        var command = CreateCommand();

        _eligibility
            .GetEligibilityAsync(_institutionId, Arg.Any<CancellationToken>())
            .Returns(InstitutionEligibility.Eligible);

        _accounts
            .ExistsAsync(_institutionId, _currency, Arg.Any<CancellationToken>())
            .Returns(true);

        // Act
        var result = await CreateSut().Handle(command, CancellationToken.None);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(AccountApplicationErrors.AccountAlreadyExists, result.Error);

        await _accounts.Received(1)
            .ExistsAsync(_institutionId, _currency, Arg.Any<CancellationToken>());

        await _accounts.DidNotReceiveWithAnyArgs()
            .AddAsync(default!, default);

        await _unitOfWork.DidNotReceiveWithAnyArgs()
            .SaveChangesAsync(default);
    }

    // ---------- SUCCESS ----------

    [Fact]
    public async Task Handle_WhenAccountDoesNotExist_OpensAndPersistsAccount()
    {
        // Arrange
        var command = CreateCommand();

        using var cts = new CancellationTokenSource();
        var ct = cts.Token;

        _eligibility
            .GetEligibilityAsync(_institutionId, ct)
            .Returns(InstitutionEligibility.Eligible);

        _accounts
            .ExistsAsync(_institutionId, _currency, ct)
            .Returns(false);

        // Act
        var result = await CreateSut().Handle(command, ct);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.NotEqual(Guid.Empty, result.Value.Value);

        await _accounts.Received(1)
            .AddAsync(
                Arg.Is<Account>(account =>
                    account.Id == result.Value &&
                    account.InstitutionId == _institutionId &&
                    account.Currency == _currency &&
                    account.OpenedAt == Now),
                ct);

        await _unitOfWork.Received(1).SaveChangesAsync(ct);
    }

    // ---------- PERSISTENCE CONFLICT ----------

    [Fact]
    public async Task Handle_WhenUniqueConstraintConflictOccurs_ReturnsAccountAlreadyExists()
    {
        // Arrange
        var command = CreateCommand();

        _eligibility
            .GetEligibilityAsync(_institutionId, Arg.Any<CancellationToken>())
            .Returns(InstitutionEligibility.Eligible);

        _accounts
            .ExistsAsync(_institutionId, _currency, Arg.Any<CancellationToken>())
            .Returns(false);

        var exception = new PersistenceConflictException(
            AccountPersistenceConstraints.UniqueInstitutionCurrency,
            new Exception("Unique constraint violation")
        );

        _unitOfWork
            .SaveChangesAsync(Arg.Any<CancellationToken>())
            .Returns(Task.FromException<int>(exception));

        // Act
        var result = await CreateSut().Handle(
            command,
            CancellationToken.None
        );

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(AccountApplicationErrors.AccountAlreadyExists, result.Error);

        await _accounts.Received(1)
            .AddAsync(Arg.Any<Account>(), Arg.Any<CancellationToken>());

        await _unitOfWork.Received(1)
            .SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenDifferentPersistenceConflictOccurs_PropagatesException()
    {
        // Arrange
        var command = CreateCommand();

        _eligibility
            .GetEligibilityAsync(_institutionId, Arg.Any<CancellationToken>())
            .Returns(InstitutionEligibility.Eligible);

        _accounts
            .ExistsAsync(_institutionId, _currency, Arg.Any<CancellationToken>())
            .Returns(false);

        var exception = new PersistenceConflictException(
            "UX_OtherConstraint",
            new Exception("Another unique constraint violation")
        );

        _unitOfWork
            .SaveChangesAsync(Arg.Any<CancellationToken>())
            .Returns(Task.FromException<int>(exception));

        // Act & Assert
        var thrown = await Assert.ThrowsAsync<PersistenceConflictException>(
            () => CreateSut().Handle(command, CancellationToken.None)
        );

        Assert.Same(exception, thrown);
    }

    // ---------- DOMAIN VALIDATION ----------

    [Fact]
    public async Task Handle_WhenDomainValidationFails_ReturnsDomainErrorWithoutPersisting()
    {
        // Arrange
        var command = new OpenAccountCommand(
            _institutionId,
            null!
        );

        _eligibility
            .GetEligibilityAsync(_institutionId, Arg.Any<CancellationToken>())
            .Returns(InstitutionEligibility.Eligible);

        _accounts
            .ExistsAsync(_institutionId, null!, Arg.Any<CancellationToken>())
            .Returns(false);

        // Act
        var result = await CreateSut().Handle(command, CancellationToken.None);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(AccountErrors.CurrencyRequired, result.Error);

        await _accounts.DidNotReceiveWithAnyArgs()
            .AddAsync(default!, default);

        await _unitOfWork.DidNotReceiveWithAnyArgs()
            .SaveChangesAsync(default);
    }

    // ---------- UNEXPECTED EXCEPTION ----------

    [Fact]
    public async Task Handle_WhenEligibilityProviderThrowsUnexpectedException_PropagatesException()
    {
        // Arrange
        var command = CreateCommand();
        var exception = new InvalidOperationException(
            "Unexpected institution lookup failure."
        );

        _eligibility
            .GetEligibilityAsync(
                _institutionId,
                Arg.Any<CancellationToken>()
            )
            .Returns(_ => Task.FromException<InstitutionEligibility>(exception));

        // Act
        var thrown = await Assert.ThrowsAsync<InvalidOperationException>(
            () => CreateSut().Handle(command, CancellationToken.None)
        );

        // Assert
        Assert.Same(exception, thrown);
    }

    // ---------- CANCELLATION ----------

    [Fact]
    public async Task Handle_WhenEligibilityLookupIsCancelled_PropagatesCancellation()
    {
        // Arrange
        var command = CreateCommand();

        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        _eligibility
            .GetEligibilityAsync(_institutionId, cts.Token)
            .Returns(_ => Task.FromCanceled<InstitutionEligibility>(cts.Token));

        // Act & Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => CreateSut().Handle(command, cts.Token)
        );

        await _accounts.DidNotReceiveWithAnyArgs()
            .ExistsAsync(default!, default!, default);
    }

    [Fact]
    public async Task Handle_WhenAccountLookupIsCancelled_PropagatesCancellation()
    {
        // Arrange
        var command = CreateCommand();

        using var cts = new CancellationTokenSource();

        _eligibility
            .GetEligibilityAsync(_institutionId, cts.Token)
            .Returns(InstitutionEligibility.Eligible);

        await cts.CancelAsync();

        _accounts
            .ExistsAsync(_institutionId, _currency, cts.Token)
            .Returns(_ => Task.FromCanceled<bool>(cts.Token));

        // Act & Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => CreateSut().Handle(command, cts.Token)
        );

        await _accounts.DidNotReceiveWithAnyArgs()
            .AddAsync(default!, default);

        await _unitOfWork.DidNotReceiveWithAnyArgs()
            .SaveChangesAsync(default);
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}