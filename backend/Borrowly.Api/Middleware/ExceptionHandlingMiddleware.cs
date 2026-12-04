using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Text.Json;
using Borrowly.Application.Common.Exceptions;

namespace Borrowly.Api.Middleware;

public sealed class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(
        RequestDelegate next,
        ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var (statusCode, code, message) = exception switch
        {
            DomainValidationException ex => (HttpStatusCode.BadRequest, ex.Code, ex.Message),
            AuthenticationFailedException ex => (HttpStatusCode.Unauthorized, ex.Code, ex.Message),
            ForbiddenAccessException ex => (HttpStatusCode.Forbidden, ex.Code, ex.Message),
            ResourceNotFoundException ex => (HttpStatusCode.NotFound, ex.Code, ex.Message),
            DbUpdateConcurrencyException => (HttpStatusCode.Conflict, "CONCURRENCY_CONFLICT",
                "The requested operation conflicts with another request. Please try again."),
            DuplicateActiveBorrowingException ex => (HttpStatusCode.Conflict, ex.Code, ex.Message),
            ConflictException ex => (HttpStatusCode.Conflict, ex.Code, ex.Message),
            TooManyRequestsException ex => (HttpStatusCode.TooManyRequests, ex.Code, ex.Message),
            ArgumentException ex => (HttpStatusCode.BadRequest, "VALIDATION_ERROR", ex.Message),
            InvalidOperationException ex when IsSafeConfigurationOrBusinessError(ex) =>
                (HttpStatusCode.BadRequest, "OPERATION_FAILED", ex.Message),
            _ => (HttpStatusCode.InternalServerError, "INTERNAL_SERVER_ERROR",
                "An unexpected error occurred. Please try again later.")
        };

        if ((int)statusCode >= 500)
        {
            _logger.LogError(exception, "Unhandled exception on {Method} {Path}.", context.Request.Method, context.Request.Path);
        }
        else
        {
            _logger.LogWarning(
                "Handled error {Code} ({StatusCode}) on {Method} {Path}: {Message}",
                code,
                (int)statusCode,
                context.Request.Method,
                context.Request.Path,
                message);
        }

        context.Response.StatusCode = (int)statusCode;
        context.Response.ContentType = "application/json";

        var payload = new
        {
            statusCode = (int)statusCode,
            code,
            message,
            traceId = context.TraceIdentifier
        };

        await context.Response.WriteAsync(JsonSerializer.Serialize(payload));
    }

    private static bool IsSafeConfigurationOrBusinessError(InvalidOperationException ex)
    {
        return !ex.Message.Contains("SqlConnection", StringComparison.OrdinalIgnoreCase)
            && !ex.Message.Contains("password", StringComparison.OrdinalIgnoreCase);
    }
}
