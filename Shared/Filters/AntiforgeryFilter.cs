namespace Shared.Filters;

using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc.Filters;
using Shared.Responses;

public class AntiforgeryFilter : IAsyncActionFilter
{
    private readonly IAntiforgery _antiforgery;
    private readonly ILogger<AntiforgeryFilter> _logger;

    public AntiforgeryFilter(IAntiforgery antiforgery, ILogger<AntiforgeryFilter> logger)
    {
        _antiforgery = antiforgery;
        _logger = logger;
    }

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var method = context.HttpContext.Request.Method;

        // Chỉ validate với method có khả năng thay đổi state
        if (method is "GET" or "HEAD" or "OPTIONS")
        {
            await next();
            return;
        }

        try
        {
            await _antiforgery.ValidateRequestAsync(context.HttpContext);
        }
        catch (AntiforgeryValidationException ave)
        {
            _logger.LogError(ave, "CSRF token không hợp lệ hoặc bị thiếu");
            context.Result = ApiResponse.Error<BaseResponse>($"CSRF token không hợp lệ hoặc bị thiếu: {ave.Message}", 419).ToActionResult();
            return;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Lỗi khi validate CSRF token");
            context.Result = ApiResponse.Error<BaseResponse>("Phát sinh lỗi, vui lòng thử lại sau", 500).ToActionResult();
            return;
        }

        await next();
    }
}