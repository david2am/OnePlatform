
using Microsoft.Extensions.Logging;
using NSubstitute;
using OnePlatform.Clearing.Accounts.Application;
using OnePlatform.Clearing.Accounts.Application.Queries;
using OnePlatform.Clearing.Accounts.Domain.Entities;
using OnePlatform.Clearing.Accounts.Domain.Enums;
using OnePlatform.Clearing.Accounts.Domain.ValueObjects;
using OnePlatform.Clearing.Institutions.Domain.ValueObjects;
using OnePlatform.Clearing.Shared.Domain.ValueObjects;

namespace OnePlatform.Clearing.Tests.Accounts.Application.Queries;

public sealed class GetAccountsByInstitutionIdQueryHandlerTests
{
    private readonly IAccountRepository _accounts =
        Substitute.For<IAccountRepository>();

    private readonly GetAccountsByInstitutionIdQueryHandler _sut;

    private readonly InstitutionId _institutionId =
        InstitutionId.FromGuid(Guid.NewGuid());

    private readonly Currency _usd =
        Currency.Create("USD").Value;

    private readonly ILogger<GetAccountsByInstitutionIdQueryHandler> _logger =
    Substitute.For<ILogger<GetAccountsByInstitutionIdQueryHandler>>();

    public GetAccountsByInstitutionIdQueryHandlerTests()
    {
        _sut = new GetAccountsByInstitutionIdQueryHandler(
            _accounts,
            _logger
        );
    }

    private Account CreateAccount(
        Currency? currency = null,
        DateTimeOffset? openedAt = null)
    {
        return Account.Open(
            _institutionId,
            currency ?? _usd,
            openedAt ?? DateTimeOffset.UtcNow
        ).Value;
    }

    [Fact]
    public async Task Handle_WhenInstitutionIdIsEmpty_ReturnsValidationError()
    {
        // Arrange
        var query = new GetAccountsByInstitutionIdQuery(Guid.Empty);

        // Act
        var result = await _sut.Handle(query, CancellationToken.None);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(InstitutionIdErrors.Required, result.Error);

        await _accounts.DidNotReceiveWithAnyArgs()
            .GetByInstitutionIdAsync(default!, default);
    }

    [Fact]
    public async Task Handle_WhenInstitutionHasNoAccounts_ReturnsEmptyCollection()
    {
        // Arrange
        var query = new GetAccountsByInstitutionIdQuery(
            _institutionId.Value
        );

        _accounts
            .GetByInstitutionIdAsync(
                _institutionId,
                Arg.Any<CancellationToken>()
            )
            .Returns(Array.Empty<Account>());

        // Act
        var result = await _sut.Handle(query, CancellationToken.None);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Empty(result.Value);

        await _accounts.Received(1)
            .GetByInstitutionIdAsync(
                _institutionId,
                Arg.Any<CancellationToken>()
            );
    }

    [Fact]
    public async Task Handle_WhenInstitutionHasOneAccount_ReturnsMappedResponse()
    {
        // Arrange
        var openedAt = new DateTimeOffset(
            2026, 12, 14, 10, 30, 0, TimeSpan.Zero
        );

        var account = CreateAccount(openedAt: openedAt);

        var query = new GetAccountsByInstitutionIdQuery(
            _institutionId.Value
        );

        _accounts
            .GetByInstitutionIdAsync(
                _institutionId,
                Arg.Any<CancellationToken>()
            )
            .Returns(new[] { account });

        // Act
        var result = await _sut.Handle(query, CancellationToken.None);

        // Assert
        Assert.True(result.IsSuccess);

        var response = Assert.Single(result.Value);

        Assert.Equal(account.Id, response.Id);
        Assert.Equal(account.InstitutionId, response.InstitutionId);
        Assert.Equal(account.Currency, response.Currency);
        Assert.Equal(AccountStatus.Active, response.Status);
        Assert.Equal(openedAt, response.OpenedAt);
    }

    [Fact]
    public async Task Handle_WhenInstitutionHasMultipleAccounts_ReturnsAllMappedResponses()
    {
        // Arrange
        var eur = Currency.Create("EUR").Value;

        var firstOpenedAt = new DateTimeOffset(
            2026, 12, 10, 9, 0, 0, TimeSpan.Zero
        );

        var secondOpenedAt = new DateTimeOffset(
            2026, 12, 12, 14, 0, 0, TimeSpan.Zero
        );

        var firstAccount = CreateAccount(
            _usd,
            firstOpenedAt
        );

        var secondAccount = CreateAccount(
            eur,
            secondOpenedAt
        );

        secondAccount.Freeze("Account under review");

        var query = new GetAccountsByInstitutionIdQuery(
            _institutionId.Value
        );

        _accounts
            .GetByInstitutionIdAsync(
                _institutionId,
                Arg.Any<CancellationToken>()
            )
            .Returns(new[] { firstAccount, secondAccount });

        // Act
        var result = await _sut.Handle(query, CancellationToken.None);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.Value.Count);

        var firstResponse = result.Value[0];
        var secondResponse = result.Value[1];

        Assert.Equal(firstAccount.Id, firstResponse.Id);
        Assert.Equal(firstAccount.Currency, firstResponse.Currency);
        Assert.Equal(AccountStatus.Active, firstResponse.Status);
        Assert.Equal(firstOpenedAt, firstResponse.OpenedAt);

        Assert.Equal(secondAccount.Id, secondResponse.Id);
        Assert.Equal(secondAccount.Currency, secondResponse.Currency);
        Assert.Equal(AccountStatus.Frozen, secondResponse.Status);
        Assert.Equal(secondOpenedAt, secondResponse.OpenedAt);
    }
}
