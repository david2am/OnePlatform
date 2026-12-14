using NSubstitute;
using NSubstitute.ExceptionExtensions;
using OnePlatform.Clearing.Institutions.Application;
using OnePlatform.Clearing.Institutions.Application.Commands;
using OnePlatform.Clearing.Institutions.Application.Errors;
using OnePlatform.Clearing.Institutions.Application.Persistence;
using OnePlatform.Clearing.Institutions.Domain.Entities;
using OnePlatform.Clearing.Institutions.Domain.ValueObjects;
using OnePlatform.Clearing.Shared.Application.Abstractions;
using OnePlatform.Clearing.Shared.Application.Exceptions;
using OnePlatform.Clearing.Shared.Domain.ValueObjects;
using OnePlatform.Clearing.Tests.TestSuiteUtils;

namespace OnePlatform.Clearing.Tests.Institutions.Application.Commands;

public sealed class RegisterInstitutionCommandHandlerTests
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

  private readonly RegisterInstitutionCommandHandler _handler;

  public RegisterInstitutionCommandHandlerTests()
  {
    _institutions
      .When(r => r.AddAsync(Arg.Any<Institution>(), Arg.Any<CancellationToken>()))
      .Do(call => _addedInstitution = call.Arg<Institution>());

    _handler = new RegisterInstitutionCommandHandler(
      _institutions,
      _unitOfWork,
      _timeProvider);
  }

  [Fact]
  public async Task Handle_WhenRoutingNumberIsNew_RegistersNonMemberInstitutionAndSaves()
  {
    // Arrange
    var command = new RegisterInstitutionCommand(ValidName(), ValidRoutingNumber(), IsMember: false);
    _institutions.ExistsByRoutingNumberAsync(command.RoutingNumber, _ct).Returns(false);

    // Act
    var result = await _handler.Handle(command, _ct);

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
  }

  [Fact]
  public async Task Handle_WhenIsMember_EnrollsInstitutionUsingClockTime()
  {
    // Arrange
    var command = new RegisterInstitutionCommand(ValidName(), ValidRoutingNumber(), IsMember: true);
    _institutions.ExistsByRoutingNumberAsync(command.RoutingNumber, _ct).Returns(false);

    // Act
    var result = await _handler.Handle(command, _ct);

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
    var result = await _handler.Handle(command, _ct);

    // Assert
    Assert.True(result.IsFailure);
    Assert.Equal(InstitutionApplicationErrors.InstitutionAlreadyExists, result.Error);

    await _institutions.DidNotReceive().AddAsync(Arg.Any<Institution>(), Arg.Any<CancellationToken>());
    await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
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
    var result = await _handler.Handle(command, _ct);

    // Assert
    Assert.True(result.IsFailure);
    Assert.Equal(InstitutionApplicationErrors.InstitutionAlreadyExists, result.Error);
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
      () => _handler.Handle(command, _ct));

    // Assert
    Assert.Same(exception, thrown);
  }

  [Fact]
  public async Task Handle_WhenNameIsNull_ReturnsNameRequiredAndDoesNotPersist()
  {
    // Arrange
    var command = new RegisterInstitutionCommand(null!, ValidRoutingNumber(), IsMember: false);

    // Act
    var result = await _handler.Handle(command, _ct);

    // Assert
    Assert.True(result.IsFailure);
    Assert.Equal(InstitutionErrors.NameRequired, result.Error);

    await _institutions.DidNotReceive().AddAsync(Arg.Any<Institution>(), Arg.Any<CancellationToken>());
    await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
  }

  [Fact]
  public async Task Handle_WhenRoutingNumberIsNull_ReturnsRoutingNumberRequiredAndDoesNotPersist()
  {
    // Arrange
    var command = new RegisterInstitutionCommand(ValidName(), null!, IsMember: false);

    // Act
    var result = await _handler.Handle(command, _ct);

    // Assert
    Assert.True(result.IsFailure);
    Assert.Equal(InstitutionErrors.RoutingNumberRequired, result.Error);

    await _institutions.DidNotReceive().AddAsync(Arg.Any<Institution>(), Arg.Any<CancellationToken>());
    await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
  }

  // ---- Helpers -------------------------------------------------------

  private static Name ValidName() =>
    Name.Create("First National Bank").Value;

  private static RoutingNumber ValidRoutingNumber() =>
    RoutingNumber.Create(ValidRoutingNumberValue).Value;

  private static PersistenceConflictException ConflictOn(string constraintName) =>
    new(constraintName, new InvalidOperationException());
}