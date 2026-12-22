
using MediatR;
using Microsoft.AspNetCore.Mvc;
using OnePlatform.Api.Common;
using OnePlatform.Clearing.Accounts.Application.Commands;
using OnePlatform.Clearing.Accounts.Application.Queries;
using OnePlatform.Clearing.Accounts.Domain.ValueObjects;

namespace OnePlatform.Api.Accounts;

[Route("api/accounts")]
public sealed class AccountsController(ISender sender)
    : ApiControllerBase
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
            ? CreatedAtAction(
                nameof(GetById),
                new { id = result.Value.Value },
                new { accountId = result.Value.Value })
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

        return result.IsSuccess
            ? NoContent()
            : ToProblem(result.Error);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(
        Guid id,
        CancellationToken ct)
    {
        var query = new GetAccountByIdQuery(id);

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
}
