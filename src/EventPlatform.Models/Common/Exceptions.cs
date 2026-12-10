namespace EventPlatform.Models.Common;

public class BusinessException : Exception
{
    public BusinessException(string message, IDictionary<string, string>? fieldErrors = null)
        : base(message)
    {
        FieldErrors = fieldErrors ?? new Dictionary<string, string>();
    }

    public IDictionary<string, string> FieldErrors { get; }
}

public class NotFoundException : Exception
{
    public NotFoundException(string message = "The requested item was not found.") : base(message) { }
}
