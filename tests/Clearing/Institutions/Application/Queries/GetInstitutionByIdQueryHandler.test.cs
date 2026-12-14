
using NSubstitute;
using OnePlatform.Clearing.Institutions.Application;
using OnePlatform.Clearing.Institutions.Application.Errors;
using OnePlatform.Clearing.Institutions.Application.Queries;
using OnePlatform.Clearing.Institutions.Domain.Entities;
using OnePlatform.Clearing.Institutions.Domain.ValueObjects;
using OnePlatform.Clearing.Shared.Domain.ValueObjects;

namespace OnePlatform.Clearing.Tests.Application.Institutions.Queries;

public sealed class GetInstitutionByIdQueryHandlerTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 12, 14, 15, 0, 0, TimeSpan.Zero);

    private readonly IInstitutionRepository _institutions;

    private readonly GetInstitutionByIdQueryHandler _sut;

    public GetInstitutionByIdQueryHandlerTests()
    {
        _institutions = Substitute.For<IInstitutionRepository>();

        _sut = new GetInstitutionByIdQueryHandler(
            _institutions
        );
    }

    [Fact]
    public async Task Handle_WhenIdIsEmpty_ReturnsValidationError()
    {
        // Arrange
        var query = new GetInstitutionByIdQuery(Guid.Empty);

        // Act
        var result = await _sut.Handle(
            query,
            CancellationToken.None
        );

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(
            InstitutionIdErrors.Required,
            result.Error
        );

        await _institutions
            .DidNotReceiveWithAnyArgs()
            .GetByIdAsync(
                default!,
                default
            );
    }

    [Fact]
    public async Task Handle_WhenInstitutionDoesNotExist_ReturnsNotFound()
    {
        // Arrange
        var id = Guid.CreateVersion7();

        var query = new GetInstitutionByIdQuery(id);

        var institutionId = InstitutionId.FromGuid(id);

        using var cts = new CancellationTokenSource();
        var ct = cts.Token;

        _institutions
            .GetByIdAsync(institutionId, ct)
            .Returns((Institution?)null);

        // Act
        var result = await _sut.Handle(query, ct);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(
            InstitutionApplicationErrors.InstitutionNotFoundById(id),
            result.Error
        );

        await _institutions
            .Received(1)
            .GetByIdAsync(institutionId, ct);
    }

    [Fact]
    public async Task Handle_WhenInstitutionExistsAndIsMember_ReturnsInstitutionResponse()
    {
        // Arrange
        var institution = CreateInstitution(
            isMember: true,
            now: Now
        );

        var query = new GetInstitutionByIdQuery(
            institution.Id.Value
        );

        using var cts = new CancellationTokenSource();
        var ct = cts.Token;

        _institutions
            .GetByIdAsync(institution.Id, ct)
            .Returns(institution);

        // Act
        var result = await _sut.Handle(query, ct);

        // Assert
        Assert.True(result.IsSuccess);

        var response = result.Value;

        Assert.Equal(institution.Name, response.Name);
        Assert.Equal(institution.RoutingNumber, response.RoutingNumber);
        Assert.True(response.IsMember);
        Assert.Equal(
            institution.MembershipSince,
            response.MembershipSince
        );

        await _institutions
            .Received(1)
            .GetByIdAsync(institution.Id, ct);
    }

    [Fact]
    public async Task Handle_WhenInstitutionExistsAndIsNotMember_ReturnsInstitutionResponseWithoutMembershipDate()
    {
        // Arrange
        var institution = CreateInstitution(
            isMember: false,
            now: Now
        );

        var query = new GetInstitutionByIdQuery(
            institution.Id.Value
        );

        using var cts = new CancellationTokenSource();
        var ct = cts.Token;

        _institutions
            .GetByIdAsync(institution.Id, ct)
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
            .GetByIdAsync(institution.Id, ct);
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
