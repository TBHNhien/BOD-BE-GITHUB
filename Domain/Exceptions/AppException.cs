using System.Globalization;

namespace Domain.Exceptions;

public class AppException : Exception
{
    public AppException()
    {
    }

    protected AppException(string message) : base(message)
    {
    }

    public AppException(string message, params object[] args)
        : base(string.Format(CultureInfo.CurrentCulture, message, args))
    {
    }
}