
using NSubstitute;
using OnePlatform.Clearing.Institutions.Application;
using OnePlatform.Clearing.Institutions.Application.Errors;
using OnePlatform.Clearing.Institutions.Application.Queries;
using OnePlatform.Clearing.Institutions.Domain.Entities;
using OnePlatform.Clearing.Institutions.Domain.ValueObjects;
using OnePlatform.Clearing.Shared.Domain.ValueObjects;

namespace OnePlatform.Clearing.Tests.Application.Institutions.Queries;

public sealed class GetInstitutionByRoutingNumberQueryHandlerTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 12, 14, 15, 0, 0, TimeSpan.Zero);

    private readonly IInstitutionRepository _institutions;

    private readonly GetInstitutionByRoutingNumberQueryHandler _sut;

    public GetInstitutionByRoutingNumberQueryHandlerTests()
    {
        _institutions = Substitute.For<IInstitutionRepository>();

        _sut = new GetInstitutionByRoutingNumberQueryHandler(
            _institutions
        );
    }

    [Fact]
    public async Task Handle_WhenRoutingNumberIsInvalid_ReturnsValidationError()
    {
        // Arrange
        var query = new GetInstitutionByRoutingNumberQuery(
            "123456789"
        );

        // Act
        var result = await _sut.Handle(
            query,
            CancellationToken.None
        );

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(
            RoutingNumberErrors.Invalid,
            result.Error
        );

        await _institutions
            .DidNotReceiveWithAnyArgs()
            .GetByRoutingNumberAsync(
                default!,
                default
            );
    }

    [Fact]
    public async Task Handle_WhenInstitutionDoesNotExist_ReturnsNotFound()
    {
        // Arrange
        const string routingNumber = "021000021";

        var query = new GetInstitutionByRoutingNumberQuery(
            routingNumber
        );

        var routingNumberValue = RoutingNumber.Create(
            routingNumber
        ).Value;

        _institutions
            .GetByRoutingNumberAsync(
                routingNumberValue,
                Arg.Any<CancellationToken>()
            )
            .Returns((Institution?)null);

        using var cts = new CancellationTokenSource();
        var ct = cts.Token;

        // Act
        var result = await _sut.Handle(query, ct);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(
            InstitutionApplicationErrors.InstitutionNotFound(routingNumber),
            result.Error
        );

        await _institutions
            .Received(1)
            .GetByRoutingNumberAsync(routingNumberValue, ct);
    }

    [Fact]
    public async Task Handle_WhenInstitutionExistsAndIsMember_ReturnsInstitutionResponse()
    {
        // Arrange
        const string routingNumber = "021000021";

        var institution = CreateInstitution(
            isMember: true,
            now: Now
        );

        var query = new GetInstitutionByRoutingNumberQuery(
            routingNumber
        );

        var routingNumberValue = RoutingNumber.Create(
            routingNumber
        ).Value;

        using var cts = new CancellationTokenSource();
        var ct = cts.Token;

        _institutions
            .GetByRoutingNumberAsync(routingNumberValue, ct)
            .Returns(institution);

        // Act
        var result = await _sut.Handle(query, ct);

        // Assert
        Assert.True(result.IsSuccess);

        var response = result.Value;

        Assert.Equal(institution.Name, response.Name);
        Assert.Equal(institution.RoutingNumber, response.RoutingNumber);
        Assert.True(response.IsMember);
        Assert.Equal(institution.MembershipSince, response.MembershipSince);

        await _institutions
            .Received(1)
            .GetByRoutingNumberAsync(routingNumberValue, ct);
    }

    [Fact]
    public async Task Handle_WhenInstitutionExistsAndIsNotMember_ReturnsInstitutionResponseWithoutMembershipDate()
    {
        // Arrange
        const string routingNumber = "021000021";

        var institution = CreateInstitution(
            isMember: false,
            now: Now
        );

        var query = new GetInstitutionByRoutingNumberQuery(
            routingNumber
        );

        var routingNumberValue = RoutingNumber.Create(
            routingNumber
        ).Value;

        using var cts = new CancellationTokenSource();
        var ct = cts.Token;

        _institutions
            .GetByRoutingNumberAsync(routingNumberValue, ct)
            .Returns(institution);

        // Act
        var result = await _sut.Handle(query, ct);

        // Assert
        Assert.True(result.IsSuccess);

        var response = result.Value;

        Assert.Equal(institution.Name, response.Name);
        Assert.Equal(institution.RoutingNumber, response.RoutingNumber);
        Assert.False(response.IsMember);
        Assert.Null(response.MembershipSince);

        await _institutions
            .Received(1)
            .GetByRoutingNumberAsync(routingNumberValue, ct);
    }

    private static Institution CreateInstitution(
        bool isMember,
        DateTimeOffset now
    )
    {
        var name = Name.Create("Test Credit Union").Value;

        var routingNumber = RoutingNumber.Create("021000021").Value;

        return Institution.Register(
            name,
            routingNumber,
            isMember,
            now
        ).Value;
    }
}
