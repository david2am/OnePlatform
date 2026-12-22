using MediatR;
using Microsoft.AspNetCore.Mvc;
using OnePlatform.Clearing.Institutions.Application.Commands;
using OnePlatform.Clearing.Institutions.Application.Errors;
using OnePlatform.Clearing.Institutions.Application.Queries;
using OnePlatform.Clearing.Institutions.Domain.ValueObjects;
using OnePlatform.Clearing.Shared.Domain.Results;

namespace OnePlatform.Api.Institutions;

[ApiController]
[Route("api/institutions")]
public sealed class InstitutionsController(ISender sender) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreateInstitutionRequest request,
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
            ? Ok(result.Value)
            : ToProblem(result.Error);
    }

    [HttpGet("{id:guid}")]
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

    private ObjectResult ToProblem(Error error)
    {
        var statusCode =
            error.Code == InstitutionApplicationErrors.DependencyUnavailable.Code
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