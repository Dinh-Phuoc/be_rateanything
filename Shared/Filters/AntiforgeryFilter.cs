namespace Shared.Filters;

using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc.Filters;
using Shared.Responses;

public class AntiforgeryFilter : IAsyncActionFilter
{
    private readonly IAntiforgery _antiforgery;

    public AntiforgeryFilter(IAntiforgery antiforgery)
    {
        _antiforgery = antiforgery;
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
        catch (AntiforgeryValidationException)
        {
            context.Result = new Microsoft.AspNetCore.Mvc.ObjectResult(
                ApiResponse.Error("CSRF token không hợp lệ hoặc bị thiếu", 403, traceId: context.HttpContext.TraceIdentifier))
            {
                StatusCode = 403,
            };
            return;
        }

        await next();
    }
}