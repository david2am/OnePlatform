using MediatR;
using Microsoft.AspNetCore.Mvc;
using OnePlatform.Clearing.Institutions.Application.Commands;
using OnePlatform.Clearing.Institutions.Application.Queries;
using OnePlatform.Clearing.Institutions.Domain.ValueObjects;
using OnePlatform.Clearing.Shared.Domain.Exceptions;

namespace OnePlatform.Api.Institutions;

[ApiController]
[Route("api/institutions")]
public sealed class InstitutionsController(ISender sender) : ControllerBase
{
  [HttpPost]
  public async Task<IActionResult> Create(
    [FromBody] CreateInstitutionRequest request,
    CancellationToken ct
  )
  {
    var commandResult = request.ToCommand();

    if (commandResult.IsFailure)
      return ToProblem(commandResult.Error);

    var result = await sender.Send(commandResult.Value, ct);
    return result.IsSuccess
      ? Ok(result.Value)
      : BadRequest(result.Error);
  }

  [HttpPut("{id:guid}/membership")]
  public async Task<IActionResult> EnrollAsMember(
    Guid id,
    CancellationToken ct
  )
  {
     var institutionId = InstitutionId.Create(id);

    if (institutionId.IsFailure)
        return ToProblem(institutionId.Error);

    var command = new EnrollInstitutionAsMemberCommand(institutionId.Value);

    var result = await sender.Send(command, ct);

    return result.IsSuccess
        ? Ok(result.Value)
        : ToProblem(result.Error);
  }

  [HttpGet("id:guid")]
  public async Task<IActionResult> GetById(
    Guid id,
    CancellationToken ct
  )
  {
    var query = new GetInstitutionByIdQuery(id);

    var response = await sender.Send(query, ct);

    return response.IsSuccess
      ? Ok(response.Value)
      : NotFound(response.Error);
  }

  [HttpGet]
  public async Task<IActionResult> GetByRoutingNumber(
    [FromQuery] string routingNumber,
    CancellationToken ct
  )
  {
    var query = new GetInstitutionByRoutingNumberQuery(routingNumber);

    var response = await sender.Send(query, ct);

    return response.IsSuccess
      ? Ok(response.Value)
      : NotFound(response.Error);
  }

  private ObjectResult ToProblem(Error error) => Problem(
    title: error.Code,
    detail: error.Message,
    statusCode: error.Type switch
    {
        ErrorType.Validation => 422,
        ErrorType.Conflict => 409,
        ErrorType.NotFound => 404,
        _ => 500
    });
}