using System.Diagnostics;

namespace OnePlatform.Clearing.Shared.Application.Exceptions;
public sealed class ActivityException
{  
  public static void RecordException(Activity? activity, Exception ex)
    {
      activity?.SetStatus(ActivityStatusCode.Error, ex.Message);
      activity?.AddException(ex);
    }
}