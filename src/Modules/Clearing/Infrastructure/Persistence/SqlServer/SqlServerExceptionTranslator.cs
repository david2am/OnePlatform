using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using OnePlatform.Clearing.Shared.Application.Exceptions;

namespace OnePlatform.Clearing.Infrastructure.Persistence.SqlServer;

internal static class SqlServerExceptionTranslator
{
    public static Exception? Translate(Exception exception)
    {
        if (exception is not DbUpdateException dbException)
            return null;

        var sqlException = FindSqlException(dbException);

        if (sqlException is null)
            return null;

        // Preserve existing uniqueness conflict handling.
        if (sqlException.Number is 2601 or 2627)
        {
            var constraintName = ExtractConstraintName(
                sqlException.Message
            );

            if (constraintName is not null)
            {
                return new PersistenceConflictException(
                    constraintName,
                    dbException
                );
            }
        }

        // Translate transient database availability failures.
        if (sqlException.IsTransient)
        {
            return new DependencyUnavailableException(
                "The database is temporarily unavailable.",
                dbException
            );
        }

        return null;
    }

    private static SqlException? FindSqlException(Exception exception)
    {
        Exception? current = exception;

        while (current is not null)
        {
            if (current is SqlException sqlException)
                return sqlException;

            current = current.InnerException;
        }

        return null;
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