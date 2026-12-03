namespace OnePlatform.Clearing.Shared.Application.Exceptions;

public sealed class PersistenceConflictException : Exception
{
    public string ConstraintName { get; }

    public PersistenceConflictException(
        string constraintName,
        Exception innerException
    ) : base(
        $"A persistence conflict occurred: {constraintName}",
        innerException
    )
    {
        ConstraintName = constraintName;
    }
}