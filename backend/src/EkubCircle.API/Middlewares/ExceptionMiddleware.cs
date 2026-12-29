using System.Net;
using System.Security.Authentication;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using EkubCircle.Application.Exceptions;
using EkubCircle.Domain.Exceptions;

namespace EkubCircle.API.Middlewares;

public class ExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionMiddleware> _logger;

    public ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger)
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
            _logger.LogError(ex, "Unhandled exception: {Message}", ex.Message);
            await HandleExceptionAsync(context, ex);
        }
    }

    private static Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        context.Response.ContentType = "application/json";

        var statusCode = exception switch
        {
            AuthenticationException => HttpStatusCode.Unauthorized,
            KeyNotFoundException or NotFoundException => HttpStatusCode.NotFound,
            UnauthorizedAccessException => HttpStatusCode.Forbidden,
            DbUpdateConcurrencyException => HttpStatusCode.Conflict,
            DbUpdateException dbEx when IsUniqueConstraintViolation(dbEx) => HttpStatusCode.Conflict,
            DbUpdateException => HttpStatusCode.BadRequest,
            InvalidOperationException or ArgumentException or BusinessRuleViolationException or EkubRuleViolationException => HttpStatusCode.BadRequest,
            _ => HttpStatusCode.InternalServerError
        };

        context.Response.StatusCode = (int)statusCode;

        var safeMessage = statusCode switch
        {
            HttpStatusCode.InternalServerError => "An unexpected server error occurred.",
            HttpStatusCode.Conflict => "The request conflicted with a concurrent update or existing record. Please refresh and try again.",
            HttpStatusCode.BadRequest when exception is DbUpdateException => "The submitted data violated a database integrity rule.",
            _ => exception.Message
        };

        var response = new
        {
            status = (int)statusCode,
            message = safeMessage
        };

        var json = JsonSerializer.Serialize(response);
        return context.Response.WriteAsync(json);
    }

    private static bool IsUniqueConstraintViolation(DbUpdateException ex)
    {
        var msg = ex.InnerException?.Message ?? ex.Message;
        return msg.Contains("UNIQUE constraint", StringComparison.OrdinalIgnoreCase)
            || msg.Contains("duplicate key", StringComparison.OrdinalIgnoreCase)
            || msg.Contains("23505", StringComparison.OrdinalIgnoreCase);
    }
}
