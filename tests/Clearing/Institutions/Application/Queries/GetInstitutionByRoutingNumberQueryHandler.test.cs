
using System.Diagnostics;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using OnePlatform.Clearing.Institutions.Application;
using OnePlatform.Clearing.Institutions.Application.Errors;
using OnePlatform.Clearing.Institutions.Application.Exceptions;
using OnePlatform.Clearing.Institutions.Application.Queries;
using OnePlatform.Clearing.Institutions.Application.Telemetry;
using OnePlatform.Clearing.Institutions.Domain.Entities;
using OnePlatform.Clearing.Institutions.Domain.ValueObjects;
using OnePlatform.Clearing.Shared.Domain.Results;
using OnePlatform.Clearing.Shared.Domain.ValueObjects;

namespace OnePlatform.Clearing.Tests.Application.Institutions.Queries;

public sealed class GetInstitutionByRoutingNumberQueryHandlerTests : IDisposable
{
    private const string ValidRoutingNumber = "021000021";

    private static readonly DateTimeOffset Now =
        new(2026, 12, 14, 15, 0, 0, TimeSpan.Zero);

    private readonly IInstitutionRepository _institutions =
        Substitute.For<IInstitutionRepository>();

    private readonly CancellationToken _ct =
        new CancellationTokenSource().Token;

    private readonly ActivityListener _listener;
    private readonly List<Activity> _activities = [];
    private ActivityTraceId _traceId;

    private readonly GetInstitutionByRoutingNumberQueryHandler _sut;

    public GetInstitutionByRoutingNumberQueryHandlerTests()
    {
        _sut = new GetInstitutionByRoutingNumberQueryHandler(_institutions);

        var sourceName = InstitutionTelemetry.ActivitySource.Name;

        _listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == sourceName,

            Sample = (ref ActivityCreationOptions<ActivityContext> _) =>
                ActivitySamplingResult.AllDataAndRecorded,

            ActivityStopped = activity =>
            {
                if (activity.TraceId == _traceId)
                    _activities.Add(activity);
            }
        };

        ActivitySource.AddActivityListener(_listener);
    }

    public void Dispose() => _listener.Dispose();

    [Fact]
    public async Task Handle_WhenRoutingNumberIsInvalid_ReturnsValidationError()
    {
        // Act
        var result = await HandleAsync("123456789", _ct);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(RoutingNumberErrors.Invalid, result.Error);

        var activity = AssertResultTag(
            InstitutionTelemetry.Results.InvalidDomain);

        Assert.Equal(ActivityStatusCode.Unset, activity.Status);

        await _institutions.DidNotReceiveWithAnyArgs()
            .GetByRoutingNumberAsync(default!, default);
    }

    [Fact]
    public async Task Handle_WhenInstitutionDoesNotExist_ReturnsNotFound()
    {
        // Arrange
        _institutions
            .GetByRoutingNumberAsync(RoutingNumberValue(), _ct)
            .Returns((Institution?)null);

        // Act
        var result = await HandleAsync(ValidRoutingNumber, _ct);

        // Assert
        Assert.True(result.IsFailure);

        Assert.Equal(
            InstitutionApplicationErrors.InstitutionNotFound(ValidRoutingNumber),
            result.Error);

        AssertResultTag(InstitutionTelemetry.Results.NotFound);

        await _institutions.Received(1)
            .GetByRoutingNumberAsync(RoutingNumberValue(), _ct);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Handle_WhenInstitutionExists_ReturnsInstitutionResponse(
        bool isMember)
    {
        // Arrange
        var institution = CreateInstitution(isMember);

        _institutions
            .GetByRoutingNumberAsync(RoutingNumberValue(), _ct)
            .Returns(institution);

        // Act
        var result = await HandleAsync(ValidRoutingNumber, _ct);

        // Assert
        Assert.True(result.IsSuccess);

        Assert.Equal(institution.Name, result.Value.Name);
        Assert.Equal(institution.RoutingNumber, result.Value.RoutingNumber);
        Assert.Equal(isMember, result.Value.IsMember);

        Assert.Equal<DateTimeOffset?>(
            isMember ? Now : null,
            result.Value.MembershipSince);

        var activity = AssertResultTag(
            InstitutionTelemetry.Results.Success);

        Assert.Equal(ActivityStatusCode.Unset, activity.Status);

        Assert.Equal(
            isMember,
            activity.GetTagItem(InstitutionTelemetry.Tags.IsMember));

        await _institutions.Received(1)
            .GetByRoutingNumberAsync(RoutingNumberValue(), _ct);
    }

    [Fact]
    public async Task Handle_WhenDependencyIsUnavailable_ReturnsDependencyUnavailable()
    {
        // Arrange
        var exception = new InstitutionDependencyUnavailableException(
            "Database unavailable",
            new TimeoutException());

        _institutions
            .GetByRoutingNumberAsync(RoutingNumberValue(), _ct)
            .ThrowsAsync(exception);

        // Act
        var result = await HandleAsync(ValidRoutingNumber, _ct);

        // Assert
        Assert.True(result.IsFailure);

        Assert.Equal(
            InstitutionApplicationErrors.DependencyUnavailable,
            result.Error);

        AssertExceptionRecorded(
            InstitutionTelemetry.Results.DependencyUnavailable);
    }

    [Fact]
    public async Task Handle_WhenUnexpectedErrorOccurs_ReturnsUnexpectedError()
    {
        // Arrange
        var exception = new InvalidOperationException("Boom");

        _institutions
            .GetByRoutingNumberAsync(RoutingNumberValue(), _ct)
            .ThrowsAsync(exception);

        // Act
        var result = await HandleAsync(ValidRoutingNumber, _ct);

        // Assert
        Assert.True(result.IsFailure);

        Assert.Equal(
            InstitutionApplicationErrors.UnexpectedError,
            result.Error);

        AssertExceptionRecorded(
            InstitutionTelemetry.Results.UnexpectedError);
    }

    [Fact]
    public async Task Handle_WhenCallerCancels_RethrowsWithoutSettingResultTag()
    {
        // Arrange
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        _institutions
            .GetByRoutingNumberAsync(RoutingNumberValue(), cts.Token)
            .ThrowsAsync(new OperationCanceledException(cts.Token));

        // Act
        await Assert.ThrowsAsync<OperationCanceledException>(
            () => HandleAsync(ValidRoutingNumber, cts.Token));

        // Assert
        var activity = Assert.Single(_activities);

        Assert.Null(
            activity.GetTagItem(InstitutionTelemetry.Tags.Result));

        Assert.Equal(ActivityStatusCode.Unset, activity.Status);
    }

    // ---- Helpers -------------------------------------------------------

    private async Task<Result<InstitutionResponse>> HandleAsync(
        string routingNumber,
        CancellationToken ct)
    {
        using var testActivity = new Activity("test").Start();

        _traceId = testActivity.TraceId;

        return await _sut.Handle(
            new GetInstitutionByRoutingNumberQuery(routingNumber),
            ct);
    }

    private static RoutingNumber RoutingNumberValue() =>
        RoutingNumber.Create(ValidRoutingNumber).Value;

    private static Institution CreateInstitution(bool isMember) =>
        Institution.Register(
            Name.Create("Test Credit Union").Value,
            RoutingNumberValue(),
            isMember,
            Now).Value;

    private Activity AssertResultTag(string expected)
    {
        var activity = Assert.Single(_activities);

        Assert.Equal(
            expected,
            activity.GetTagItem(InstitutionTelemetry.Tags.Result));

        return activity;
    }

    private void AssertExceptionRecorded(string expectedResult)
    {
        var activity = AssertResultTag(expectedResult);

        Assert.Equal(ActivityStatusCode.Error, activity.Status);
    }
}
