namespace SIRAR.Core.Exceptions;

public class BusinessRuleException(string message, string rule = "") : Exception(message)
{
    public string Rule { get; } = rule;
}

public class NotFoundException(string message) : Exception(message);

public class ConflictException(string message) : Exception(message);
