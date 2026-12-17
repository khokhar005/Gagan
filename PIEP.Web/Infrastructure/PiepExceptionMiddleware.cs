using System.Text.Json;

namespace PIEP.Web.Infrastructure;

/// <summary>
/// Ensures AJAX / JSON requests receive structured JSON errors instead of HTML error pages,
/// preventing unhandled JSON parse errors on the client across all demo roles.
/// </summary>
public class PiepExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<PiepExceptionMiddleware> _logger;

    public PiepExceptionMiddleware(RequestDelegate next, ILogger<PiepExceptionMiddleware> logger)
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
            _logger.LogError(ex, "Unhandled PIEP exception on {Method} {Path}", context.Request.Method, context.Request.Path);

            var isAjaxOrApi =
                context.Request.Path.StartsWithSegments("/api") ||
                context.Request.Headers.XRequestedWith == "XMLHttpRequest" ||
                context.Request.Headers.Accept.ToString().Contains("application/json", StringComparison.OrdinalIgnoreCase) ||
                context.Request.ContentType?.Contains("application/json", StringComparison.OrdinalIgnoreCase) == true;

            if (isAjaxOrApi && !context.Response.HasStarted)
            {
                context.Response.Clear();
                context.Response.StatusCode = ex is UnauthorizedAccessException
                    ? StatusCodes.Status403Forbidden
                    : StatusCodes.Status500InternalServerError;
                context.Response.ContentType = "application/json";

                var payload = JsonSerializer.Serialize(new
                {
                    success = false,
                    message = ex is UnauthorizedAccessException
                        ? ex.Message
                        : "An unexpected server error occurred while processing your request."
                });
                await context.Response.WriteAsync(payload);
                return;
            }

            throw;
        }
    }
}
