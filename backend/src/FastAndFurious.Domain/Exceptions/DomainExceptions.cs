namespace FastAndFurious.Domain.Exceptions;

public abstract class DomainException : Exception
{
    protected DomainException(string message, string code) : base(message)
    {
        Code = code;
    }

    public string Code { get; }
}

public sealed class ContractValidationException : DomainException
{
    public ContractValidationException(string message, IReadOnlyList<string>? errors = null)
        : base(message, "CONTRACT_INVALID")
    {
        Errors = errors ?? [message];
    }

    public IReadOnlyList<string> Errors { get; }
}

public sealed class BusinessRuleException : DomainException
{
    public BusinessRuleException(string message, string code = "BUSINESS_RULE")
        : base(message, code)
    {
    }
}

public sealed class ResourceNotFoundException : DomainException
{
    public ResourceNotFoundException(string message)
        : base(message, "NOT_FOUND")
    {
    }
}

public sealed class UnauthorizedException : DomainException
{
    public UnauthorizedException(string message = "Credenciales inválidas.")
        : base(message, "UNAUTHORIZED")
    {
    }
}

public sealed class UserBlockedException : DomainException
{
    public UserBlockedException()
        : base("El usuario está bloqueado.", "USER_BLOCKED")
    {
    }
}

public sealed class StartupVerificationException : Exception
{
    public StartupVerificationException(string message) : base(message)
    {
    }
}
