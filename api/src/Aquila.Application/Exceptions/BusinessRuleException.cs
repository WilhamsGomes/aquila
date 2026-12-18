namespace Aquila.Application.Exceptions;

public class BusinessRuleException(string message, string? code = null) : AppException(message, code);
