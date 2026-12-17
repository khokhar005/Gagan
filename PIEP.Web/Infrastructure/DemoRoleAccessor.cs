using Microsoft.AspNetCore.Http.Features;
using PIEP.BLL.Interfaces;
using PIEP.Models.Enums;
using PIEP.Models.ViewModels;

namespace PIEP.Web.Infrastructure;

public interface IDemoRoleAccessor
{
    DemoUserContext GetCurrentUser(HttpContext httpContext);
    DemoUserContext SetCurrentRole(HttpContext httpContext, string roleKey);
}

public class DemoRoleAccessor : IDemoRoleAccessor
{
    public const string RoleCookieName = "PIEP_DEMO_ROLE";
    public const string RoleSessionKey = "PIEP_DEMO_ROLE";

    private readonly IDemoContextService _demoContextService;

    public DemoRoleAccessor(IDemoContextService demoContextService)
    {
        _demoContextService = demoContextService;
    }

    public DemoUserContext GetCurrentUser(HttpContext httpContext)
    {
        string? roleKey = null;

        // Read safely so SignalR WebSocket hub invocations never throw on started responses
        if (httpContext.Features.Get<ISessionFeature>()?.Session is not null)
        {
            try
            {
                roleKey = httpContext.Session.GetString(RoleSessionKey);
            }
            catch
            {
                // Fallback to cookie below
            }
        }

        if (string.IsNullOrWhiteSpace(roleKey))
        {
            httpContext.Request.Cookies.TryGetValue(RoleCookieName, out roleKey);
            if (!string.IsNullOrWhiteSpace(roleKey) &&
                !httpContext.Response.HasStarted &&
                httpContext.Features.Get<ISessionFeature>()?.Session is not null)
            {
                try
                {
                    httpContext.Session.SetString(RoleSessionKey, roleKey);
                }
                catch
                {
                    // Ignore if response/websocket already started
                }
            }
        }

        return _demoContextService.GetUserContext(roleKey);
    }

    public DemoUserContext SetCurrentRole(HttpContext httpContext, string roleKey)
    {
        if (!Enum.TryParse<DemoRole>(roleKey, ignoreCase: true, out var parsedRole))
        {
            parsedRole = DemoRole.ED_Projects;
        }

        var normalized = parsedRole.ToString();
        if (!httpContext.Response.HasStarted && httpContext.Features.Get<ISessionFeature>()?.Session is not null)
        {
            httpContext.Session.SetString(RoleSessionKey, normalized);
        }

        httpContext.Response.Cookies.Append(RoleCookieName, normalized, new CookieOptions
        {
            HttpOnly = true,
            IsEssential = true,
            SameSite = SameSiteMode.Lax,
            Expires = DateTimeOffset.UtcNow.AddDays(7)
        });

        return _demoContextService.GetUserContext(parsedRole);
    }
}
