using System.Diagnostics;
using System.Net;
using System.Text.Json;
using LibraryManagement.Application.Common.Results;

namespace LibraryManagement.API.Common.Middlewares;

public class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;
    private readonly IHostEnvironment _env;

    public GlobalExceptionMiddleware(
        RequestDelegate next,
        ILogger<GlobalExceptionMiddleware> logger,
        IHostEnvironment env)
    {
        _next = next;
        _logger = logger;
        _env = env;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            var traceId = Activity.Current?.Id ?? context.TraceIdentifier;

            _logger.LogError(
                ex,
                "Unhandled exception. Path={Path} Method={Method} TraceId={TraceId}",
                context.Request.Path.Value,
                context.Request.Method,
                traceId);

            await WriteErrorResponseAsync(context, ex);
        }
    }

    private async Task WriteErrorResponseAsync(HttpContext context, Exception exception)
    {
        if (context.Response.HasStarted)
        {
            throw exception;
        }

        context.Response.ContentType = "application/json";

        ServiceResult<object> result = exception switch
        {
            UnauthorizedAccessException => ServiceResult<object>.Unauthorized(exception.Message),
            ArgumentException => ServiceResult<object>.BadRequest(exception.Message),
            KeyNotFoundException => ServiceResult<object>.NotFound(exception.Message),
            _ => ServiceResult<object>.Failure(
                _env.IsDevelopment()
                    ? exception.Message
                    : "An unexpected error occurred.")
        };

        context.Response.StatusCode = (int)result.StatusCode;

        var payload = new
        {
            success = result.Success,
            message = result.Message,
            data = result.Data,
            statusCode = (int)result.StatusCode
        };

        await context.Response.WriteAsync(
            JsonSerializer.Serialize(payload, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            }));
    }
}
