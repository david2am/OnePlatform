using OnePlatform.Clearing.Institutions.Domain.Entities;
using OnePlatform.Clearing.Institutions.Domain.ValueObjects;
using OnePlatform.Clearing.Shared.Application.Abstractions;

namespace OnePlatform.Clearing.Institutions.Application.Commands;

public sealed record EnrollInstitutionAsMemberCommand(
  InstitutionId Id
) : ICommand<Institution>;