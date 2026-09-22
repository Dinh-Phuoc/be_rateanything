namespace Shared.Middleware;

using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Shared.Responses;

public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;
    private readonly IHostEnvironment _env;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger, IHostEnvironment env)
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
            _logger.LogError(ex, "Unhandled exception occurred: {Message}", ex.Message);
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        context.Response.ContentType = "application/json";

        var statusCode = exception switch
        {
            DbUpdateException => 409,
            UnauthorizedAccessException => 401,
            _ => 500,
        };

        var message = exception switch
        {
            DbUpdateException => "Lỗi khi lưu dữ liệu, vui lòng thử lại",
            UnauthorizedAccessException => "Không có quyền truy cập",
            _ => "Đã có lỗi xảy ra, vui lòng thử lại sau",
        };

        context.Response.StatusCode = statusCode;
        var response = ApiResponse.Error(
            message,
            statusCode,
            error: _env.IsDevelopment() ? exception.ToString() : null
         ).ToActionResult();
        System.Console.WriteLine(JsonSerializer.Serialize(response));
        await context.Response.WriteAsync(JsonSerializer.Serialize(response));
    }
}