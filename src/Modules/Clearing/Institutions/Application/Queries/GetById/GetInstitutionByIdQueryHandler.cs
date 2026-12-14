using OnePlatform.Clearing.Institutions.Application.Errors;
using OnePlatform.Clearing.Institutions.Domain.ValueObjects;
using OnePlatform.Clearing.Shared.Application.Abstractions;
using OnePlatform.Clearing.Shared.Domain.Results;

namespace OnePlatform.Clearing.Institutions.Application.Queries;

public sealed class GetInstitutionByIdQueryHandler
  : IQueryHandler<GetInstitutionByIdQuery, InstitutionResponse>
{
  private readonly IInstitutionRepository _institutions;

  public GetInstitutionByIdQueryHandler(
    IInstitutionRepository institutions
  )
  {
    _institutions = institutions;
  }

  public async Task<Result<InstitutionResponse>> Handle(
    GetInstitutionByIdQuery request,
    CancellationToken ct
  )
  {
    var idResult = InstitutionId.Create(request.Id);
    if (idResult.IsFailure)
      return Result.Failure<InstitutionResponse>(idResult.Error);

    var institution = await _institutions.GetByIdAsync(
      idResult.Value, ct
    );

    if (institution is null)
      return Result.Failure<InstitutionResponse>(
        InstitutionApplicationErrors.InstitutionNotFoundById(request.Id)
      );

    var response = new InstitutionResponse(
      institution.Name,
      institution.RoutingNumber,
      institution.IsMember,
      institution.MembershipSince
    );
    return Result.Success(response);
  }
}