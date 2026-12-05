using QTKD.API.Exceptions;

namespace QTKD.API.Middleware;

public sealed class BusinessExceptionMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (BusinessException ex) when (!context.Response.HasStarted)
        {
            await Results.Problem(statusCode: ex.StatusCode, detail: ex.Message).ExecuteAsync(context);
        }
    }
}
