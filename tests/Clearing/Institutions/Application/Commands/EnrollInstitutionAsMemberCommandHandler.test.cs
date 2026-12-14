
using NSubstitute;
using OnePlatform.Clearing.Institutions.Application;
using OnePlatform.Clearing.Institutions.Application.Commands;
using OnePlatform.Clearing.Institutions.Application.Errors;
using OnePlatform.Clearing.Institutions.Domain.Entities;
using OnePlatform.Clearing.Institutions.Domain.ValueObjects;
using OnePlatform.Clearing.Shared.Application.Abstractions;
using OnePlatform.Clearing.Shared.Domain.ValueObjects;

namespace OnePlatform.Clearing.Tests.Application.Institutions.Commands;

public sealed class EnrollInstitutionAsMemberCommandHandlerTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 12, 14, 10, 0, 0, TimeSpan.FromHours(-5));

    private readonly IInstitutionRepository _institutions;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    private readonly EnrollInstitutionAsMemberCommandHandler _sut;

    public EnrollInstitutionAsMemberCommandHandlerTests()
    {
        _institutions = Substitute.For<IInstitutionRepository>();
        _unitOfWork = Substitute.For<IUnitOfWork>();
        _timeProvider = new FixedTimeProvider(Now);

        _sut = new EnrollInstitutionAsMemberCommandHandler(
            _institutions,
            _unitOfWork,
            _timeProvider
        );
    }

    [Fact]
    public async Task Handle_WhenInstitutionDoesNotExist_ReturnsNotFound()
    {
        // Arrange
        var command = new EnrollInstitutionAsMemberCommand(
            InstitutionId.New()
        );

        using var cts = new CancellationTokenSource();
        var ct = cts.Token;

        _institutions
            .GetByIdAsync(command.Id, ct)
            .Returns((Institution?)null);

        // Act
        var result = await _sut.Handle(command, ct);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(
            InstitutionApplicationErrors.InstitutionShouldExists,
            result.Error
        );

        await _institutions
            .Received(1)
            .GetByIdAsync(command.Id, ct);

        await _unitOfWork
            .DidNotReceive()
            .SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenInstitutionIsAlreadyMember_ReturnsAlreadyMemberError()
    {
        // Arrange
        var institution = CreateInstitution(
            isMember: true,
            now: Now.AddDays(-30)
        );

        var command = new EnrollInstitutionAsMemberCommand(
            institution.Id
        );

        using var cts = new CancellationTokenSource();
        var ct = cts.Token;

        _institutions
            .GetByIdAsync(command.Id, ct)
            .Returns(institution);

        // Act
        var result = await _sut.Handle(command, ct);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(
            InstitutionErrors.AlreadyMember,
            result.Error
        );

        Assert.True(institution.IsMember);

        await _unitOfWork
            .DidNotReceive()
            .SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenInstitutionIsNotMember_EnrollsSuccessfully()
    {
        // Arrange
        var institution = CreateInstitution(
            isMember: false,
            now: Now.AddDays(-30)
        );

        var command = new EnrollInstitutionAsMemberCommand(
            institution.Id
        );

        using var cts = new CancellationTokenSource();
        var ct = cts.Token;

        _institutions
            .GetByIdAsync(command.Id, ct)
            .Returns(institution);

        // Act
        var result = await _sut.Handle(command, ct);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(institution.Id, result.Value);

        Assert.True(institution.IsMember);
        Assert.Equal(Now.ToUniversalTime(), institution.MembershipSince);

        await _institutions
            .Received(1)
            .GetByIdAsync(command.Id, ct);

        await _unitOfWork
            .Received(1)
            .SaveChangesAsync(ct);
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

    private sealed class FixedTimeProvider : TimeProvider
    {
        private readonly DateTimeOffset _now;

        public FixedTimeProvider(DateTimeOffset now)
        {
            _now = now;
        }

        public override DateTimeOffset GetUtcNow() => _now;
    }
}
