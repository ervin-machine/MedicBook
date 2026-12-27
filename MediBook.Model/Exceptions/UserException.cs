namespace MediBook.Model.Exceptions;

public class UserException : Exception
{
    public UserException(string message) : base(message) { }
}

public class NotFoundException : UserException
{
    public NotFoundException(string message) : base(message) { }
}

public class RequestValidationException : UserException
{
    public IDictionary<string, string[]> Errors { get; }

    public RequestValidationException(string message, IDictionary<string, string[]> errors) : base(message)
    {
        Errors = errors;
    }

    public RequestValidationException(string field, string error)
        : this("Podaci nisu ispravni.", new Dictionary<string, string[]> { [field] = [error] })
    {
    }
}

public class UnauthorizedException : UserException
{
    public UnauthorizedException(string message) : base(message) { }
}

public class ForbiddenException : UserException
{
    public ForbiddenException(string message) : base(message) { }
}

public class ConflictException : UserException
{
    public ConflictException(string message) : base(message) { }
}