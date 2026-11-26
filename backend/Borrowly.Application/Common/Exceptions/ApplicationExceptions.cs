namespace Borrowly.Application.Common.Exceptions;

public abstract class ApplicationExceptionBase : Exception
{
    public string Code { get; }

    protected ApplicationExceptionBase(string message, string code)
        : base(message)
    {
        Code = code;
    }
}

public sealed class DomainValidationException : ApplicationExceptionBase
{
    public DomainValidationException(string message, string code = "VALIDATION_ERROR")
        : base(message, code) { }
}

public sealed class AuthenticationFailedException : ApplicationExceptionBase
{
    public AuthenticationFailedException(string message, string code = "AUTHENTICATION_FAILED")
        : base(message, code) { }
}

public sealed class ForbiddenAccessException : ApplicationExceptionBase
{
    public ForbiddenAccessException(string message, string code = "FORBIDDEN")
        : base(message, code) { }
}

public sealed class ResourceNotFoundException : ApplicationExceptionBase
{
    public ResourceNotFoundException(string message, string code = "NOT_FOUND")
        : base(message, code) { }
}

public sealed class ConflictException : ApplicationExceptionBase
{
    public ConflictException(string message, string code = "CONFLICT")
        : base(message, code) { }
}

public sealed class TooManyRequestsException : ApplicationExceptionBase
{
    public TooManyRequestsException(string message, string code = "RATE_LIMITED")
        : base(message, code) { }
}
