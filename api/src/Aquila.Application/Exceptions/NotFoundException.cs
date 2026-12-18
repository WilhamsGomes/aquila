namespace Aquila.Application.Exceptions;

public class NotFoundException(string message, string? code = null) : AppException(message, code);
