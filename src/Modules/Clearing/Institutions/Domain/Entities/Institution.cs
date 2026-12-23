
using OnePlatform.Clearing.Institutions.Domain.Events;
using OnePlatform.Clearing.Institutions.Domain.ValueObjects;
using OnePlatform.Clearing.Shared.Domain.Entities;
using OnePlatform.Clearing.Shared.Domain.Results;
using OnePlatform.Clearing.Shared.Domain.ValueObjects;

namespace OnePlatform.Clearing.Institutions.Domain.Entities;

public sealed class Institution : AggregateRoot<InstitutionId>
{
  public Name Name { get; private set; }
  public RoutingNumber RoutingNumber { get; private set; }
  public bool IsMember { get; private set; }
  public DateTimeOffset? MembershipSince { get; private set; }

  private Institution() : base(null!)
  {
    Name = null!;
    RoutingNumber = null!;
  }

  private Institution(
    InstitutionId id,
    Name name,
    RoutingNumber routingNumber) : base(id)
  {
    Name = name;
    RoutingNumber = routingNumber;
  }

  public static Result<Institution> Register(
    Name name,
    RoutingNumber routingNumber,
    bool isMember,
    DateTimeOffset now // TODO: this could be romeved using DateTimeOffset.UtcNow instead
  )
  {
    if (name is null)
      return Result.Failure<Institution>(
          InstitutionErrors.NameRequired);

    if (routingNumber is null)
      return Result.Failure<Institution>(
          InstitutionErrors.RoutingNumberRequired);

    var institution = new Institution(
        InstitutionId.New(),
        name,
        routingNumber
      );

    institution.RaiseDomainEvent(
      new InstitutionRegisteredDomainEvent(institution.Id, now.ToUniversalTime())
    );

    if (isMember)
    {
        var enrollmentResult = institution.EnrollAsMember(now);

        if (enrollmentResult.IsFailure)
            return Result.Failure<Institution>(
                enrollmentResult.Error);
    }

    return Result.Success(institution);
  }

  public Result EnrollAsMember(DateTimeOffset now)
  {
    if (IsMember)
      return Result.Failure(
          InstitutionErrors.AlreadyMember);

    IsMember = true;
    var utcNow = now.ToUniversalTime();
    MembershipSince = utcNow;

    RaiseDomainEvent(
      new InstitutionEnrolledAsMemberDomainEvent(Id, utcNow)
    );

    return Result.Success();
  }
}

public static class InstitutionErrors
{
  public static readonly Error NameRequired = new(
    "Institution.NameRequired",
    "Name is required.",
    ErrorType.Validation);
  
  public static readonly Error RoutingNumberRequired = new(
    "Institution.RoutingNumberRequired",
    "Routing Number is required.",
    ErrorType.Validation);

  public static readonly Error AlreadyMember = new(
    "Institution.AlreadyMember",
    "Institution is already a member.",
    ErrorType.Conflict);
}