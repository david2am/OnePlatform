using Microsoft.Data.SqlClient;
using OnePlatform.Clearing.Shared.Application.Exceptions;

namespace OnePlatform.Clearing.Infrastructure.Persistence.SqlServer;

internal static class SqlServerExceptionTranslator
{
  public static PersistenceConflictException? Translate(
    Exception exception
  )
  {
    if (exception is not Microsoft.EntityFrameworkCore.DbUpdateException dbException)
        return null;

    if (dbException.InnerException is not SqlException sqlException)
        return null;

    if (sqlException.Number is not (2601 or 2627))
        return null;

    var constraintName = ExtractConstraintName(
        sqlException.Message
    );

    if (constraintName is null)
        return null;

    return new PersistenceConflictException(
        constraintName,
        dbException
    );
}

private static string? ExtractConstraintName(string message)
{
    var patterns = new[]
    {
        @"unique index '([^']+)'",
        @"UNIQUE KEY constraint '([^']+)'"
    };

    foreach (var pattern in patterns)
    {
        var match = System.Text.RegularExpressions.Regex.Match(
            message,
            pattern,
            System.Text.RegularExpressions.RegexOptions.IgnoreCase
        );

        if (match.Success)
            return match.Groups[1].Value;
    }

    return null;
  }
}