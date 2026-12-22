
using Microsoft.AspNetCore.Mvc;
using OnePlatform.Clearing.Shared.Domain.Results;

namespace OnePlatform.Api.Common;

[ApiController]
public abstract class ApiControllerBase : ControllerBase
{
    protected ObjectResult ToProblem(Error error)
    {
        var statusCode = error.Type switch
        {
            ErrorType.Validation =>
                StatusCodes.Status422UnprocessableEntity,

            ErrorType.Conflict =>
                StatusCodes.Status409Conflict,

            ErrorType.NotFound =>
                StatusCodes.Status404NotFound,

            ErrorType.DependencyUnavailable =>
                StatusCodes.Status503ServiceUnavailable,

            _ =>
                StatusCodes.Status500InternalServerError
        };

        var detail = error.Type == ErrorType.Failure
            ? "An unexpected error occurred."
            : error.Message;

        Response.Headers.CacheControl = "no-store";

        return Problem(
            title: error.Code,
            detail: detail,
            statusCode: statusCode,
            instance: HttpContext.Request.Path);
    }
}
