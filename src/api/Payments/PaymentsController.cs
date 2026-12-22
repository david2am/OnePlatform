
using MediatR;
using Microsoft.AspNetCore.Mvc;
using OnePlatform.Api.Common;
using OnePlatform.Clearing.Payments.Application.Queries;

namespace OnePlatform.Api.Payments;

[Route("api/payments")]
public sealed class PaymentsController(ISender sender)
    : ApiControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Submit(
        [FromBody] ReceivePaymentRequest request,
        CancellationToken ct)
    {
        var commandResult = request.ToCommand();

        if (commandResult.IsFailure)
            return ToProblem(commandResult.Error);

        var result = await sender.Send(commandResult.Value, ct);

        return result.IsSuccess
          ? AcceptedAtAction(
              nameof(GetById),
              new { id = result.Value.Value },
              new { paymentId = result.Value.Value })
          : ToProblem(result.Error);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(
        Guid id,
        CancellationToken ct)
    {
        var query = new GetPaymentByIdQuery(id);

        var result = await sender.Send(query, ct);

        return result.IsSuccess
            ? Ok(result.Value)
            : ToProblem(result.Error);
    }
}
