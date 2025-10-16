using Microsoft.Extensions.Logging;

namespace EventBusLibrary;

public static class ExceptionUtils
{
    public static void EnsureNotNull<T>(this T @object)
    {
        @object.EnsureNotNull<T>((object) null, LogLevel.Warning);
    }
    
    public static void EnsureNotNull<T>(this T @object, object objectId, LogLevel logLevel)
    {
        if ((object) @object == null)
            throw new Exception($"{typeof (T).Name} {objectId} not found");
    }
}

public class AppValidationException : Exception
{
    public AppValidationException(string message) : base(message)
    {
    }
}