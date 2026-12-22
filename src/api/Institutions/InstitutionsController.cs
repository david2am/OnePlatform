
using MediatR;
using Microsoft.AspNetCore.Mvc;
using OnePlatform.Api.Common;
using OnePlatform.Clearing.Institutions.Application.Commands;
using OnePlatform.Clearing.Institutions.Application.Queries;
using OnePlatform.Clearing.Institutions.Domain.ValueObjects;

namespace OnePlatform.Api.Institutions;

[Route("api/institutions")]
public sealed class InstitutionsController(ISender sender)
    : ApiControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Register(
        [FromBody] RegisterInstitutionRequest request,
        CancellationToken ct)
    {
        var commandResult = request.ToCommand();

        if (commandResult.IsFailure)
            return ToProblem(commandResult.Error);

        var result = await sender.Send(commandResult.Value, ct);

        return result.IsSuccess
            ? CreatedAtRoute(
                nameof(GetById),
                new { id = result.Value.Value },
                new { institutionId = result.Value.Value })
            : ToProblem(result.Error);
    }

    [HttpPut("{id:guid}/membership")]
    public async Task<IActionResult> EnrollAsMember(
        Guid id,
        CancellationToken ct)
    {
        var institutionId = InstitutionId.Create(id);

        if (institutionId.IsFailure)
            return ToProblem(institutionId.Error);

        var command = new EnrollInstitutionAsMemberCommand(
            institutionId.Value);

        var result = await sender.Send(command, ct);

        return result.IsSuccess
            ? NoContent()
            : ToProblem(result.Error);
    }

    [HttpGet("{id:guid}", Name = nameof(GetById))]
    public async Task<IActionResult> GetById(
        Guid id,
        CancellationToken ct)
    {
        var query = new GetInstitutionByIdQuery(id);

        var result = await sender.Send(query, ct);

        return result.IsSuccess
            ? Ok(result.Value)
            : ToProblem(result.Error);
    }

    [HttpGet]
    public async Task<IActionResult> GetByRoutingNumber(
        [FromQuery] string routingNumber,
        CancellationToken ct)
    {
        var query = new GetInstitutionByRoutingNumberQuery(routingNumber);

        var result = await sender.Send(query, ct);

        return result.IsSuccess
            ? Ok(result.Value)
            : ToProblem(result.Error);
    }
}
