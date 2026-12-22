
using OnePlatform.Clearing.Institutions.Application.Commands;
using OnePlatform.Clearing.Shared.Domain.Results;
using NameVo = OnePlatform.Clearing.Shared.Domain.ValueObjects.Name;
using RoutingNumberVo = OnePlatform.Clearing.Institutions.Domain.ValueObjects.RoutingNumber;

namespace OnePlatform.Api.Institutions;

public sealed record RegisterInstitutionRequest(
    string Name,
    string RoutingNumber,
    bool IsMember)
{
    public Result<RegisterInstitutionCommand> ToCommand()
    {
        var nameResult = NameVo.Create(Name);

        if (nameResult.IsFailure)
            return Result.Failure<RegisterInstitutionCommand>(
                nameResult.Error);

        var routingNumberResult = RoutingNumberVo.Create(RoutingNumber);

        if (routingNumberResult.IsFailure)
            return Result.Failure<RegisterInstitutionCommand>(
                routingNumberResult.Error);

        var command = new RegisterInstitutionCommand(
            nameResult.Value,
            routingNumberResult.Value,
            IsMember);

        return Result.Success(command);
    }
}
