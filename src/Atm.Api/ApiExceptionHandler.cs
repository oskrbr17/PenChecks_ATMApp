using Atm.Domain;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Atm.Api;

public sealed class ApiExceptionHandler(ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        var (status, title, code, detail) = exception switch
        {
            AccountNotFoundException e => (StatusCodes.Status404NotFound, "Account not found", e.Code, e.Message),
            InsufficientFundsException e => (StatusCodes.Status422UnprocessableEntity, "Insufficient funds", e.Code, e.Message),
            DomainException e => (StatusCodes.Status400BadRequest, "Invalid request", e.Code, e.Message),
            BadHttpRequestException => (StatusCodes.Status400BadRequest, "Invalid request", "bad_request", "The request body is missing or malformed."),
            OperationCanceledException => (StatusCodes.Status499ClientClosedRequest, "Request cancelled", "cancelled", "The request was cancelled."),
            _ => (StatusCodes.Status500InternalServerError, "Unexpected error", "unexpected_error", "An unexpected error occurred.")
        };

        if (status == StatusCodes.Status500InternalServerError)
            logger.LogError(exception, "Unhandled exception for {Method} {Path}", context.Request.Method, context.Request.Path);

        var problem = new ProblemDetails { Status = status, Title = title, Detail = detail };
        problem.Extensions["code"] = code;

        context.Response.StatusCode = status;
        await context.Response.WriteAsJsonAsync(problem, ct);
        return true;
    }
}
