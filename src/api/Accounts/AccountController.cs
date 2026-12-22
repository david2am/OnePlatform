using MediatR;
using Microsoft.AspNetCore.Mvc;
using OnePlatform.Clearing.Accounts.Application.Commands;
using OnePlatform.Clearing.Accounts.Application.Errors;
using OnePlatform.Clearing.Accounts.Application.Queries;
using OnePlatform.Clearing.Accounts.Domain.ValueObjects;
using OnePlatform.Clearing.Shared.Domain.Results;

namespace OnePlatform.Api.Accounts;

[ApiController]
[Route("api/accounts")]
public sealed class AccountController(ISender sender) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Open(
        [FromBody] OpenAccountRequest request,
        CancellationToken ct)
    {
        var commandResult = request.ToCommand();

        if (commandResult.IsFailure)
            return ToProblem(commandResult.Error);

        var result = await sender.Send(commandResult.Value, ct);

        return result.IsSuccess
            ? Ok(result.Value)
            : ToProblem(result.Error);
    }

    [HttpPut("{id:guid}/status")]
    public async Task<IActionResult> UpdateStatus(
        Guid id,
        [FromBody] ChangeAccountStatusRequest request,
        CancellationToken ct)
    {
        var accountId = AccountId.Create(id);

        if (accountId.IsFailure)
            return ToProblem(accountId.Error);

        var command = new ChangeAccountStatusCommand(
            accountId.Value,
            request.Status,
            request.Reason);

        var result = await sender.Send(command, ct);

        return result.IsFailure
            ? ToProblem(result.Error)
            : NoContent();
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(
        Guid id,
        CancellationToken ct)
    {
        var query = new GetAccountsByIdQuery(id);

        var result = await sender.Send(query, ct);

        return result.IsSuccess
            ? Ok(result.Value)
            : ToProblem(result.Error);
    }

    [HttpGet]
    public async Task<IActionResult> GetByInstitutionId(
        [FromQuery] Guid institutionId,
        CancellationToken ct)
    {
        var query = new GetAccountsByInstitutionIdQuery(institutionId);

        var result = await sender.Send(query, ct);

        return result.IsSuccess
            ? Ok(result.Value)
            : ToProblem(result.Error);
    }

    private ObjectResult ToProblem(Error error)
    {
        var statusCode = error == AccountApplicationErrors.DependencyUnavailable
            ? StatusCodes.Status503ServiceUnavailable
            : error.Type switch
            {
                ErrorType.Validation => StatusCodes.Status422UnprocessableEntity,
                ErrorType.Conflict => StatusCodes.Status409Conflict,
                ErrorType.NotFound => StatusCodes.Status404NotFound,
                _ => StatusCodes.Status500InternalServerError
            };

        return Problem(
            title: error.Code,
            detail: error.Message,
            statusCode: statusCode);
    }
}