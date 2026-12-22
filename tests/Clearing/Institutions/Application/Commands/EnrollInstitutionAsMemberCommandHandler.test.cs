using System.Diagnostics;
using Microsoft.Extensions.Logging;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using OnePlatform.Clearing.Institutions.Application;
using OnePlatform.Clearing.Institutions.Application.Commands;
using OnePlatform.Clearing.Institutions.Application.Errors;
using OnePlatform.Clearing.Institutions.Application.Telemetry;
using OnePlatform.Clearing.Institutions.Domain.Entities;
using OnePlatform.Clearing.Institutions.Domain.ValueObjects;
using OnePlatform.Clearing.Shared.Application.Abstractions;
using OnePlatform.Clearing.Shared.Application.Exceptions;
using OnePlatform.Clearing.Shared.Domain.Results;
using OnePlatform.Clearing.Shared.Domain.ValueObjects;
using OnePlatform.Clearing.Tests.TestSuiteUtils;

namespace OnePlatform.Clearing.Tests.Application.Institutions.Commands;

public sealed class EnrollInstitutionAsMemberCommandHandlerTests : IDisposable
{
    private static readonly DateTimeOffset Now =
        new(2026, 12, 14, 10, 0, 0, TimeSpan.FromHours(-5));

    private readonly IInstitutionRepository _institutions = Substitute.For<IInstitutionRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly RecordingLogger _logger = new();
    private readonly CancellationToken _ct = new CancellationTokenSource().Token;

    private readonly ActivityListener _listener;
    private readonly List<Activity> _activities = [];
    private ActivityTraceId _traceId;

    private readonly EnrollInstitutionAsMemberCommandHandler _sut;

    public EnrollInstitutionAsMemberCommandHandlerTests()
    {
        _sut = new EnrollInstitutionAsMemberCommandHandler(
            _institutions,
            _unitOfWork,
            new FakeTimeProvider(Now),
            _logger);

        // Read the name BEFORE creating the listener.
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
    public async Task Handle_WhenInstitutionDoesNotExist_ReturnsNotFound()
    {
        // Arrange
        var command = new EnrollInstitutionAsMemberCommand(InstitutionId.New());
        _institutions.GetByIdAsync(command.Id, _ct).Returns((Institution?)null);

        // Act
        var result = await HandleAsync(command, _ct);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(InstitutionApplicationErrors.InstitutionShouldExists, result.Error);
        AssertResultTag(InstitutionTelemetry.Results.NotFound);
        Assert.Empty(_logger.Entries);
        await _institutions.Received(1).GetByIdAsync(command.Id, _ct);
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenInstitutionIsAlreadyMember_ReturnsAlreadyMemberError()
    {
        // Arrange
        var institution = CreateInstitution(isMember: true);
        var command = ArrangeExisting(institution);

        // Act
        var result = await HandleAsync(command, _ct);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(InstitutionErrors.AlreadyMember, result.Error);
        Assert.True(institution.IsMember);
        AssertResultTag(InstitutionTelemetry.Results.InvalidDomain);
        Assert.Empty(_logger.Entries);
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenInstitutionIsNotMember_EnrollsSuccessfully()
    {
        // Arrange
        var institution = CreateInstitution(isMember: false);
        var command = ArrangeExisting(institution);

        // Act
        var result = await HandleAsync(command, _ct);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(institution.Id, result.Value);
        Assert.True(institution.IsMember);
        Assert.Equal<DateTimeOffset?>(Now.ToUniversalTime(), institution.MembershipSince);

        var activity = AssertResultTag(InstitutionTelemetry.Results.Success);
        Assert.Equal<object?>(
            "enroll_as_member",
            activity.GetTagItem(InstitutionTelemetry.Tags.Operation));
        Assert.Empty(_logger.Entries);

        await _institutions.Received(1).GetByIdAsync(command.Id, _ct);
        await _unitOfWork.Received(1).SaveChangesAsync(_ct);
    }

    [Fact]
    public async Task Handle_WhenDependencyIsUnavailable_ReturnsDependencyUnavailable()
    {
        // Arrange
        var command = ArrangeExisting(CreateInstitution(isMember: false));
        // Adjust if your exception has a different constructor.
        var exception = new DependencyUnavailableException(
            "Database unavailable", new TimeoutException());
        _unitOfWork.SaveChangesAsync(_ct).ThrowsAsync(exception);

        // Act
        var result = await HandleAsync(command, _ct);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(InstitutionApplicationErrors.DependencyUnavailable, result.Error);
        AssertExceptionRecorded(InstitutionTelemetry.Results.DependencyUnavailable);
        AssertSingleLog(LogLevel.Warning, exception);
    }

    [Fact]
    public async Task Handle_WhenUnexpectedErrorOccurs_LogsAndRethrows()
    {
        // Arrange
        var command = new EnrollInstitutionAsMemberCommand(InstitutionId.New());
        var exception = new InvalidOperationException("Boom");
        _institutions.GetByIdAsync(command.Id, _ct).ThrowsAsync(exception);

        // Act
        var thrown = await Assert.ThrowsAsync<InvalidOperationException>(
            () => HandleAsync(command, _ct));

        // Assert
        Assert.Same(exception, thrown);
        AssertExceptionRecorded(InstitutionTelemetry.Results.UnexpectedError);
        AssertSingleLog(LogLevel.Error, exception);
    }

    [Fact]
    public async Task Handle_WhenCallerCancels_RethrowsWithoutLogging()
    {
        // Arrange
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        var command = new EnrollInstitutionAsMemberCommand(InstitutionId.New());
        _institutions.GetByIdAsync(command.Id, cts.Token)
            .ThrowsAsync(new OperationCanceledException(cts.Token));

        // Act + Assert
        await Assert.ThrowsAsync<OperationCanceledException>(
            () => HandleAsync(command, cts.Token));

        var activity = Assert.Single(_activities);
        Assert.Null(activity.GetTagItem(InstitutionTelemetry.Tags.Result));
        Assert.Empty(_logger.Entries);
    }

    // ---- Helpers -------------------------------------------------------

    private async Task<Result<InstitutionId>> HandleAsync(
        EnrollInstitutionAsMemberCommand command,
        CancellationToken ct)
    {
        using var testActivity = new Activity("test").Start();
        _traceId = testActivity.TraceId;

        return await _sut.Handle(command, ct);
    }

    private EnrollInstitutionAsMemberCommand ArrangeExisting(Institution institution)
    {
        var command = new EnrollInstitutionAsMemberCommand(institution.Id);
        _institutions.GetByIdAsync(command.Id, _ct).Returns(institution);
        return command;
    }

    private static Institution CreateInstitution(bool isMember) =>
        Institution.Register(
            Name.Create("Test Credit Union").Value,
            RoutingNumber.Create("021000021").Value,
            isMember,
            Now.AddDays(-30)).Value;

    private Activity AssertResultTag(string expected)
    {
        var activity = Assert.Single(_activities);
        Assert.Equal<object?>(expected, activity.GetTagItem(InstitutionTelemetry.Tags.Result));
        return activity;
    }

    private void AssertExceptionRecorded(string expectedResult)
    {
        var activity = AssertResultTag(expectedResult);
        Assert.Equal(ActivityStatusCode.Error, activity.Status);
        Assert.Single(activity.Events, e => e.Name == "exception");
    }

    private void AssertSingleLog(LogLevel level, Exception exception)
    {
        var entry = Assert.Single(_logger.Entries);
        Assert.Equal(level, entry.Level);
        Assert.Same(exception, entry.Exception);
    }

    private sealed class RecordingLogger : ILogger<EnrollInstitutionAsMemberCommandHandler>
    {
        public List<(LogLevel Level, Exception? Exception)> Entries { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter) =>
            Entries.Add((logLevel, exception));
    }
}