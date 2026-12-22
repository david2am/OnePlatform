using System.Diagnostics;
using Microsoft.Extensions.Logging;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using OnePlatform.Clearing.Institutions.Application;
using OnePlatform.Clearing.Institutions.Application.Commands;
using OnePlatform.Clearing.Institutions.Application.Errors;
using OnePlatform.Clearing.Institutions.Application.Persistence;
using OnePlatform.Clearing.Institutions.Application.Telemetry;
using OnePlatform.Clearing.Institutions.Domain.Entities;
using OnePlatform.Clearing.Institutions.Domain.ValueObjects;
using OnePlatform.Clearing.Shared.Application.Abstractions;
using OnePlatform.Clearing.Shared.Application.Exceptions;
using OnePlatform.Clearing.Shared.Domain.Results;
using OnePlatform.Clearing.Shared.Domain.ValueObjects;
using OnePlatform.Clearing.Tests.TestSuiteUtils;

namespace OnePlatform.Clearing.Tests.Institutions.Application.Commands;

public sealed class RegisterInstitutionCommandHandlerTests : IDisposable
{
  // A real ABA routing number that passes the checksum.
  private const string ValidRoutingNumberValue = "021000021";

  private static readonly DateTimeOffset Now = new(2026, 12, 14, 10, 0, 0, TimeSpan.Zero);

  private readonly IInstitutionRepository _institutions = Substitute.For<IInstitutionRepository>();
  private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
  private readonly FakeTimeProvider _timeProvider = new(Now);

  // A real (non-default) token, so we can prove the handler forwards it.
  private readonly CancellationToken _ct = new CancellationTokenSource().Token;

  // The handler returns only the Id, so we capture the aggregate it hands to the repository.
  private Institution? _addedInstitution;

  private readonly RecordingLogger _logger = new();

  // Captures the spans the handler creates, only for the calls made by this test.
  private readonly ActivityListener _listener;
  private readonly List<Activity> _activities = [];
  private ActivityTraceId _traceId;

  private readonly RegisterInstitutionCommandHandler _handler;

  public RegisterInstitutionCommandHandlerTests()
  {
    _institutions
      .When(r => r.AddAsync(Arg.Any<Institution>(), Arg.Any<CancellationToken>()))
      .Do(call => _addedInstitution = call.Arg<Institution>());

    _handler = new RegisterInstitutionCommandHandler(
      _institutions,
      _unitOfWork,
      _timeProvider,
      _logger);

    // Read the name BEFORE creating the listener. Reading it inside ShouldListenTo
    // would touch InstitutionTelemetry while it is still being initialized.
    var sourceName = InstitutionTelemetry.ActivitySource.Name;

    _listener = new ActivityListener
    {
      ShouldListenTo = source => source.Name == sourceName,
      Sample = (ref ActivityCreationOptions<ActivityContext> _) =>
        ActivitySamplingResult.AllDataAndRecorded,
      ActivityStopped = activity =>
      {
        // Other test classes may run in parallel, so ignore their spans.
        if (activity.TraceId == _traceId)
          _activities.Add(activity);
      }
    };
    ActivitySource.AddActivityListener(_listener);
  }

  public void Dispose() => _listener.Dispose();

  [Fact]
  public async Task Handle_WhenRoutingNumberIsNew_RegistersNonMemberInstitutionAndSaves()
  {
    // Arrange
    var command = new RegisterInstitutionCommand(ValidName(), ValidRoutingNumber(), IsMember: false);
    _institutions.ExistsByRoutingNumberAsync(command.RoutingNumber, _ct).Returns(false);

    // Act
    var result = await HandleAsync(command, _ct);

    // Assert
    Assert.True(result.IsSuccess);

    var added = Assert.IsType<Institution>(_addedInstitution);
    Assert.Equal(added.Id, result.Value);
    Assert.Equal(command.Name, added.Name);
    Assert.Equal(command.RoutingNumber, added.RoutingNumber);
    Assert.False(added.IsMember);
    Assert.Null(added.MembershipSince);

    // The institution must be added BEFORE saving.
    Received.InOrder(() =>
    {
      _institutions.AddAsync(added, _ct);
      _unitOfWork.SaveChangesAsync(_ct);
    });

    var activity = AssertResultTag(InstitutionTelemetry.Results.Success);
    Assert.Equal<object?>("register", activity.GetTagItem(InstitutionTelemetry.Tags.Operation));
    Assert.Equal<object?>(false, activity.GetTagItem(InstitutionTelemetry.Tags.IsMember));
    Assert.Equal(ActivityStatusCode.Unset, activity.Status);
    Assert.Empty(_logger.Entries);
  }

  [Fact]
  public async Task Handle_WhenIsMember_EnrollsInstitutionUsingClockTime()
  {
    // Arrange
    var command = new RegisterInstitutionCommand(ValidName(), ValidRoutingNumber(), IsMember: true);
    _institutions.ExistsByRoutingNumberAsync(command.RoutingNumber, _ct).Returns(false);

    // Act
    var result = await HandleAsync(command, _ct);

    // Assert
    Assert.True(result.IsSuccess);

    var added = Assert.IsType<Institution>(_addedInstitution);
    Assert.Equal(added.Id, result.Value);
    Assert.True(added.IsMember);
    Assert.Equal<DateTimeOffset?>(Now, added.MembershipSince);
  }

  [Fact]
  public async Task Handle_WhenRoutingNumberAlreadyExists_ReturnsAlreadyExistsAndDoesNotPersist()
  {
    // Arrange
    var command = new RegisterInstitutionCommand(ValidName(), ValidRoutingNumber(), IsMember: false);
    _institutions.ExistsByRoutingNumberAsync(command.RoutingNumber, _ct).Returns(true);

    // Act
    var result = await HandleAsync(command, _ct);

    // Assert
    Assert.True(result.IsFailure);
    Assert.Equal(InstitutionApplicationErrors.InstitutionAlreadyExists, result.Error);

    await _institutions.DidNotReceive().AddAsync(Arg.Any<Institution>(), Arg.Any<CancellationToken>());
    await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());

    var activity = AssertResultTag(InstitutionTelemetry.Results.Duplicate);
    Assert.Equal<object?>(
      InstitutionTelemetry.DuplicateSources.PreCheck,
      activity.GetTagItem(InstitutionTelemetry.Tags.DuplicateSource));
  }

  [Fact]
  public async Task Handle_WhenUniqueRoutingNumberConstraintIsViolated_ReturnsAlreadyExists()
  {
    // Arrange: the pre-check passes, but another request wins the race
    // and the database rejects ours when saving.
    var command = new RegisterInstitutionCommand(ValidName(), ValidRoutingNumber(), IsMember: false);
    _institutions.ExistsByRoutingNumberAsync(command.RoutingNumber, _ct).Returns(false);
    _unitOfWork.SaveChangesAsync(_ct)
      .ThrowsAsync(ConflictOn(InstitutionPersistenceConstraints.UniqueRoutingNumber));

    // Act
    var result = await HandleAsync(command, _ct);

    // Assert
    Assert.True(result.IsFailure);
    Assert.Equal(InstitutionApplicationErrors.InstitutionAlreadyExists, result.Error);

    var activity = AssertResultTag(InstitutionTelemetry.Results.Duplicate);
    Assert.Equal<object?>(
      InstitutionTelemetry.DuplicateSources.UniqueConstraint,
      activity.GetTagItem(InstitutionTelemetry.Tags.DuplicateSource));
  }

  [Fact]
  public async Task Handle_WhenAnotherConstraintIsViolated_DoesNotSwallowTheException()
  {
    // Arrange
    var command = new RegisterInstitutionCommand(ValidName(), ValidRoutingNumber(), IsMember: false);
    _institutions.ExistsByRoutingNumberAsync(command.RoutingNumber, _ct).Returns(false);

    var exception = ConflictOn("UX_Some_Other_Constraint");
    _unitOfWork.SaveChangesAsync(_ct).ThrowsAsync(exception);

    // Act
    var thrown = await Assert.ThrowsAsync<PersistenceConflictException>(
      () => HandleAsync(command, _ct));

    // Assert
    Assert.Same(exception, thrown);

    AssertExceptionRecorded(InstitutionTelemetry.Results.UnexpectedError);
    AssertSingleLog(LogLevel.Error, exception);
  }

  [Fact]
  public async Task Handle_WhenNameIsNull_ReturnsNameRequiredAndDoesNotPersist()
  {
    // Arrange
    var command = new RegisterInstitutionCommand(null!, ValidRoutingNumber(), IsMember: false);

    // Act
    var result = await HandleAsync(command, _ct);

    // Assert
    Assert.True(result.IsFailure);
    Assert.Equal(InstitutionErrors.NameRequired, result.Error);

    await _institutions.DidNotReceive().AddAsync(Arg.Any<Institution>(), Arg.Any<CancellationToken>());
    await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());

    AssertResultTag(InstitutionTelemetry.Results.InvalidDomain);
  }

  [Fact]
  public async Task Handle_WhenRoutingNumberIsNull_ReturnsRoutingNumberRequiredAndDoesNotPersist()
  {
    // Arrange
    var command = new RegisterInstitutionCommand(ValidName(), null!, IsMember: false);

    // Act
    var result = await HandleAsync(command, _ct);

    // Assert
    Assert.True(result.IsFailure);
    Assert.Equal(InstitutionErrors.RoutingNumberRequired, result.Error);

    await _institutions.DidNotReceive().AddAsync(Arg.Any<Institution>(), Arg.Any<CancellationToken>());
    await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());

    AssertResultTag(InstitutionTelemetry.Results.InvalidDomain);
  }

  [Fact]
  public async Task Handle_WhenDependencyIsUnavailableOnLookup_ReturnsDependencyUnavailable()
  {
    // Arrange
    var command = ValidCommand();
    var exception = DependencyDown();
    _institutions.ExistsByRoutingNumberAsync(command.RoutingNumber, _ct).ThrowsAsync(exception);

    // Act
    var result = await HandleAsync(command, _ct);

    // Assert
    Assert.True(result.IsFailure);
    Assert.Equal(InstitutionApplicationErrors.DependencyUnavailable, result.Error);
    AssertExceptionRecorded(InstitutionTelemetry.Results.DependencyUnavailable);
    AssertSingleLog(LogLevel.Warning, exception);
    await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
  }

  [Fact]
  public async Task Handle_WhenDependencyIsUnavailableOnSave_ReturnsDependencyUnavailable()
  {
    // Arrange
    var command = ValidCommand();
    var exception = DependencyDown();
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
  public async Task Handle_WhenCallerCancels_RethrowsWithoutLogging()
  {
    // Arrange
    using var cts = new CancellationTokenSource();
    cts.Cancel();
    var command = ValidCommand();
    _institutions.ExistsByRoutingNumberAsync(command.RoutingNumber, cts.Token)
      .ThrowsAsync(new OperationCanceledException(cts.Token));

    // Act + Assert
    await Assert.ThrowsAsync<OperationCanceledException>(
      () => HandleAsync(command, cts.Token));

    var activity = Assert.Single(_activities);
    Assert.Null(activity.GetTagItem(InstitutionTelemetry.Tags.Result));
    Assert.Empty(_logger.Entries);
  }

  [Fact]
  public async Task Handle_WhenCanceledButNotByCaller_TreatsItAsUnexpectedError()
  {
    // Arrange: for example, an internal timeout. The caller's token is NOT canceled.
    var command = ValidCommand();
    var exception = new OperationCanceledException();
    _institutions.ExistsByRoutingNumberAsync(command.RoutingNumber, _ct).ThrowsAsync(exception);

    // Act + Assert
    await Assert.ThrowsAsync<OperationCanceledException>(
      () => HandleAsync(command, _ct));

    AssertExceptionRecorded(InstitutionTelemetry.Results.UnexpectedError);
    AssertSingleLog(LogLevel.Error, exception);
  }

  // ---- Helpers -------------------------------------------------------

  private static Name ValidName() =>
    Name.Create("First National Bank").Value;

  private static RoutingNumber ValidRoutingNumber() =>
    RoutingNumber.Create(ValidRoutingNumberValue).Value;

  private static PersistenceConflictException ConflictOn(string constraintName) =>
    new(constraintName, new InvalidOperationException());

  // Calls the handler inside a parent span, so we can recognize our own spans.
  private async Task<Result<InstitutionId>> HandleAsync(
    RegisterInstitutionCommand command,
    CancellationToken ct)
  {
    using var testActivity = new Activity("test").Start();
    _traceId = testActivity.TraceId;

    return await _handler.Handle(command, ct);
  }

  private Activity AssertResultTag(object expected)
  {
    var activity = Assert.Single(_activities);
    Assert.Equal<object?>(expected, activity.GetTagItem(InstitutionTelemetry.Tags.Result));
    return activity;
  }

  private void AssertExceptionRecorded(object expectedResult)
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

  private static RegisterInstitutionCommand ValidCommand() =>
    new(ValidName(), ValidRoutingNumber(), IsMember: false);

  // Adjust this line if your exception has a different constructor.
  private static DependencyUnavailableException DependencyDown() =>
    new("Database unavailable", new TimeoutException());

  // A tiny fake logger that remembers what was logged.
  private sealed class RecordingLogger : ILogger<RegisterInstitutionCommandHandler>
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