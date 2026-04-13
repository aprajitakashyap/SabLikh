using Microsoft.AspNetCore.Mvc;
using SabLikh.Application.Common.Exceptions;

namespace SabLikh.Api.Middleware;

public sealed class ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
{
    public async Task Invoke(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Unhandled exception while processing {Path}", context.Request.Path);
            await WriteProblemAsync(context, exception);
        }
    }

    private static async Task WriteProblemAsync(HttpContext context, Exception exception)
    {
        var (statusCode, title, errors) = exception switch
        {
            RequestValidationException validationException => (StatusCodes.Status400BadRequest, "Validation failed", validationException.Errors),
            ConflictException => (StatusCodes.Status409Conflict, "Conflict", (IReadOnlyDictionary<string, string[]>?)null),
            NotFoundException => (StatusCodes.Status404NotFound, "Not found", null),
            UnauthorizedException => (StatusCodes.Status401Unauthorized, "Unauthorized", null),
            _ => (StatusCodes.Status500InternalServerError, "Server error", null)
        };

        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/problem+json";

        var problem = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = exception.Message,
            Instance = context.Request.Path
        };

        if (errors is not null)
        {
            problem.Extensions["errors"] = errors;
        }

        await context.Response.WriteAsJsonAsync(problem);
    }
}
