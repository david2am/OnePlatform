namespace OnePlatform.Clearing.Shared.Domain.Results;

public enum ErrorType { Failure, Validation, DependencyUnavailable, NotFound, Conflict }
public sealed record Error(string Code, string Message, ErrorType Type = ErrorType.Failure)
{
  public static readonly Error None = new (string.Empty, string.Empty);
  public static readonly Error NullValue = new ("Error.NullValue", "The specified result value is null.");
  
}