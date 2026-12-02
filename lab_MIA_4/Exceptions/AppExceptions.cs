namespace RealEstateAgency.Exceptions;

/// <summary>Сутність не знайдено → HTTP 404.</summary>
public class NotFoundException : Exception
{
    public NotFoundException(string message) : base(message) { }
}

/// <summary>Конфлікт стану або унікальності → HTTP 409.</summary>
public class ConflictException : Exception
{
    public ConflictException(string message) : base(message) { }
}

/// <summary>Порушення бізнес-правил → HTTP 422 (разом зі списком причин).</summary>
public class BusinessRuleException : Exception
{
    public IReadOnlyList<string> Errors { get; }

    public BusinessRuleException(string message, IEnumerable<string> errors) : base(message)
    {
        Errors = errors.ToList();
    }
}

/// <summary>Невдала автентифікація (логін, refresh-токен) → HTTP 401.</summary>
public class AuthenticationFailedException : Exception
{
    public AuthenticationFailedException(string message) : base(message) { }
}
