
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;
using OnePlatform.Api.Accounts;
using OnePlatform.Clearing.Accounts.Application.Commands;
using OnePlatform.Clearing.Accounts.Application.Queries;
using OnePlatform.Clearing.Accounts.Domain.Enums;
using OnePlatform.Clearing.Accounts.Domain.ValueObjects;
using OnePlatform.Clearing.Institutions.Domain.ValueObjects;
using OnePlatform.Clearing.Shared.Domain.Results;
using OnePlatform.Clearing.Shared.Domain.ValueObjects;

namespace OnePlatform.Api.Tests.Accounts;

public sealed class AccountsControllerTests
{
    private readonly ISender _sender;
    private readonly AccountsController _sut;

    public AccountsControllerTests()
    {
        _sender = Substitute.For<ISender>();
        _sut = new AccountsController(_sender);

        _sut.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext()
        };
    }

    private static Error ValidationError =>
        new OpenAccountRequest(Guid.Empty, "USD").ToCommand().Error;

    private static AccountId CreateAccountId() =>
        AccountId.Create(Guid.NewGuid()).Value;

    private static InstitutionId CreateInstitutionId() =>
        InstitutionId.Create(Guid.NewGuid()).Value;

    private static Currency CreateCurrency() =>
        Currency.Create("USD").Value;

    private static AccountResponse CreateAccountResponse()
    {
        return new AccountResponse(
            CreateAccountId(),
            CreateInstitutionId(),
            CreateCurrency(),
            AccountStatus.Active,
            DateTimeOffset.UtcNow);
    }

    // ---------------------------------------------------------
    // Open
    // ---------------------------------------------------------

    [Fact]
    public async Task Open_WhenCommandSucceeds_ReturnsCreatedAtAction()
    {
        // Arrange
        var institutionId = Guid.NewGuid();
        var accountId = CreateAccountId();
        var request = new OpenAccountRequest(institutionId, "USD");

        using var cts = new CancellationTokenSource();

        _sender
            .Send(
                Arg.Any<IRequest<Result<AccountId>>>(),
                Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(Result.Success(accountId)));

        // Act
        var result = await _sut.Open(request, cts.Token);

        // Assert
        var createdResult = Assert.IsType<CreatedAtActionResult>(result);

        Assert.Equal(
            nameof(AccountsController.GetById),
            createdResult.ActionName);

        Assert.Equal(
            accountId.Value,
            createdResult.RouteValues!["id"]);

        var accountIdProperty = createdResult.Value!
            .GetType()
            .GetProperty("accountId");

        Assert.NotNull(accountIdProperty);

        Assert.Equal(
            accountId.Value,
            accountIdProperty.GetValue(createdResult.Value));

        await _sender.Received(1).Send(
            Arg.Is<IRequest<Result<AccountId>>>(message =>
                message.GetType() == typeof(OpenAccountCommand) &&
                ((OpenAccountCommand)message).InstitutionId.Value == institutionId &&
                ((OpenAccountCommand)message).Currency == CreateCurrency()),
            cts.Token);
    }

    [Fact]
    public async Task Open_WhenRequestIsInvalid_ReturnsValidationProblem()
    {
        // Arrange
        var request = new OpenAccountRequest(Guid.Empty, "USD");

        // Act
        var result = await _sut.Open(request, CancellationToken.None);

        // Assert
        var objectResult = Assert.IsType<ObjectResult>(result);

        Assert.Equal(
            StatusCodes.Status422UnprocessableEntity,
            objectResult.StatusCode);

        await _sender.DidNotReceive().Send(
            Arg.Any<IRequest<Result<AccountId>>>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Open_WhenCommandFails_ReturnsProblem()
    {
        // Arrange
        var request = new OpenAccountRequest(Guid.NewGuid(), "USD");

        _sender
            .Send(
                Arg.Any<IRequest<Result<AccountId>>>(),
                Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(
                Result.Failure<AccountId>(ValidationError)));

        // Act
        var result = await _sut.Open(request, CancellationToken.None);

        // Assert
        var objectResult = Assert.IsType<ObjectResult>(result);

        Assert.Equal(
            StatusCodes.Status422UnprocessableEntity,
            objectResult.StatusCode);
    }

    // ---------------------------------------------------------
    // UpdateStatus
    // ---------------------------------------------------------

        // ---------------------------------------------------------
    // UpdateStatus
    // ---------------------------------------------------------

    [Fact]
    public async Task UpdateStatus_WhenCommandSucceeds_ReturnsNoContent()
    {
        // Arrange
        var accountId = CreateAccountId();

        var request = new ChangeAccountStatusRequest(
            AccountStatus.Frozen,
            "Suspicious activity");

        using var cts = new CancellationTokenSource();

        _sender
            .Send(
                Arg.Any<IRequest<Result<AccountId>>>(),
                Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(Result.Success(accountId)));

        // Act
        var result = await _sut.UpdateStatus(accountId.Value, request, cts.Token);

        // Assert
        Assert.IsType<NoContentResult>(result);

        await _sender.Received(1).Send(
            Arg.Is<IRequest<Result<AccountId>>>(message =>
                message.GetType() == typeof(ChangeAccountStatusCommand) &&
                ((ChangeAccountStatusCommand)message).Id == accountId &&
                ((ChangeAccountStatusCommand)message).Status == request.Status &&
                ((ChangeAccountStatusCommand)message).Reason == request.Reason),
            cts.Token);
    }

    [Fact]
    public async Task UpdateStatus_WhenAccountIdIsInvalid_ReturnsValidationProblem()
    {
        // Arrange
        var request = new ChangeAccountStatusRequest(
            AccountStatus.Frozen,
            "Suspicious activity");

        // Act
        var result = await _sut.UpdateStatus(Guid.Empty, request, CancellationToken.None);

        // Assert
        var objectResult = Assert.IsType<ObjectResult>(result);

        Assert.Equal(StatusCodes.Status422UnprocessableEntity, objectResult.StatusCode);

        await _sender.DidNotReceive().Send(
            Arg.Any<IRequest<Result<AccountId>>>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateStatus_WhenCommandFails_ReturnsProblem()
    {
        // Arrange
        var request = new ChangeAccountStatusRequest(
            AccountStatus.Frozen,
            "Suspicious activity");

        _sender
            .Send(
                Arg.Any<IRequest<Result<AccountId>>>(),
                Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(Result.Failure<AccountId>(ValidationError)));

        // Act
        var result = await _sut.UpdateStatus(Guid.NewGuid(), request, CancellationToken.None);

        // Assert
        var objectResult = Assert.IsType<ObjectResult>(result);

        Assert.Equal(StatusCodes.Status422UnprocessableEntity, objectResult.StatusCode);
    }

    // ---------------------------------------------------------
    // GetById
    // ---------------------------------------------------------

    [Fact]
    public async Task GetById_WhenQuerySucceeds_ReturnsOk()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var account = CreateAccountResponse();

        using var cts = new CancellationTokenSource();

        _sender
            .Send(
                Arg.Any<IRequest<Result<AccountResponse>>>(),
                Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(Result.Success(account)));

        // Act
        var result = await _sut.GetById(accountId, cts.Token);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);

        Assert.Same(account, okResult.Value);

        await _sender.Received(1).Send(
            Arg.Is<IRequest<Result<AccountResponse>>>(message =>
                message.GetType() == typeof(GetAccountByIdQuery) &&
                ((GetAccountByIdQuery)message).Id == accountId),
            cts.Token);
    }

    [Fact]
    public async Task GetById_WhenQueryFails_ReturnsProblem()
    {
        // Arrange
        _sender
            .Send(
                Arg.Any<IRequest<Result<AccountResponse>>>(),
                Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(
                Result.Failure<AccountResponse>(ValidationError)));

        // Act
        var result = await _sut.GetById(
            Guid.NewGuid(),
            CancellationToken.None);

        // Assert
        var objectResult = Assert.IsType<ObjectResult>(result);

        Assert.Equal(
            StatusCodes.Status422UnprocessableEntity,
            objectResult.StatusCode);
    }

    // ---------------------------------------------------------
    // GetByInstitutionId
    // ---------------------------------------------------------

    [Fact]
    public async Task GetByInstitutionId_WhenQuerySucceeds_ReturnsOk()
    {
        // Arrange
        var institutionId = Guid.NewGuid();

        IReadOnlyList<AccountResponse> accounts =
        [
            CreateAccountResponse(),
            CreateAccountResponse()
        ];

        using var cts = new CancellationTokenSource();

        _sender
            .Send(
                Arg.Any<IRequest<Result<IReadOnlyList<AccountResponse>>>>(),
                Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(Result.Success(accounts)));

        // Act
        var result = await _sut.GetByInstitutionId(
            institutionId,
            cts.Token);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);

        Assert.Same(accounts, okResult.Value);

        await _sender.Received(1).Send(
            Arg.Is<IRequest<Result<IReadOnlyList<AccountResponse>>>>(message =>
                message.GetType() == typeof(GetAccountsByInstitutionIdQuery) &&
                ((GetAccountsByInstitutionIdQuery)message).InstitutionId == institutionId),
            cts.Token);
    }

    [Fact]
    public async Task GetByInstitutionId_WhenQueryFails_ReturnsProblem()
    {
        // Arrange
        _sender
            .Send(
                Arg.Any<IRequest<Result<IReadOnlyList<AccountResponse>>>>(),
                Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(
                Result.Failure<IReadOnlyList<AccountResponse>>(ValidationError)));

        // Act
        var result = await _sut.GetByInstitutionId(
            Guid.NewGuid(),
            CancellationToken.None);

        // Assert
        var objectResult = Assert.IsType<ObjectResult>(result);

        Assert.Equal(
            StatusCodes.Status422UnprocessableEntity,
            objectResult.StatusCode);
    }
}
