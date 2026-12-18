using Aquila.Application.Exceptions;
using Aquila.Domain.Exceptions;
using Aquila.Infrastructure.Persistence;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Aquila.Api.Errors;

public class ApiExceptionHandler(IProblemDetailsService problemDetails, ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public const int ClientClosedRequest = 499;

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is OperationCanceledException && httpContext.RequestAborted.IsCancellationRequested)
        {
            httpContext.Response.StatusCode = ClientClosedRequest;
            return true;
        }

        var problem = exception switch
        {
            NotFoundException e => Expected(StatusCodes.Status404NotFound, e),
            ConflictException e => Expected(StatusCodes.Status409Conflict, e),
            BusinessRuleException e => Expected(StatusCodes.Status422UnprocessableEntity, e),
            DomainException e => Expected(StatusCodes.Status400BadRequest, e),
            _ when DatabaseErrors.IsUnavailable(exception) => Unavailable(httpContext, exception),
            _ => Unexpected(httpContext, exception)
        };

        httpContext.Response.StatusCode = problem.Status!.Value;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem,
            Exception = exception
        });
    }

    private ProblemDetails Expected(int status, Exception exception)
    {
        var code = (exception as AppException)?.Code;
        if (code is null)
            logger.LogInformation("Requisição recusada com {StatusCode}: {Reason}", status, exception.Message);
        else
            logger.LogInformation("Requisição recusada com {StatusCode} ({ErrorCode}): {Reason}", status, code, exception.Message);

        var problem = new ProblemDetails { Status = status, Detail = exception.Message };
        if (code is not null)
            problem.Extensions["code"] = code;
        return problem;
    }

    private ProblemDetails Unavailable(HttpContext httpContext, Exception exception)
    {
        logger.LogError(exception, "Banco de dados indisponível ao processar {Method} {Path}", httpContext.Request.Method, httpContext.Request.Path.Value);
        httpContext.Response.Headers.RetryAfter = "5";

        return new ProblemDetails
        {
            Status = StatusCodes.Status503ServiceUnavailable,
            Detail = "O serviço está temporariamente indisponível. Tente novamente em instantes."
        };
    }

    private ProblemDetails Unexpected(HttpContext httpContext, Exception exception)
    {
        logger.LogError(exception, "Erro não tratado ao processar {Method} {Path}", httpContext.Request.Method, httpContext.Request.Path.Value);

        return new ProblemDetails
        {
            Status = StatusCodes.Status500InternalServerError,
            Detail = "Ocorreu um erro inesperado. Se o problema persistir, informe o traceId ao suporte."
        };
    }
}
