namespace Aquila.Application.Exceptions;

public class ConflictException(string message, string? code = null) : AppException(message, code);
