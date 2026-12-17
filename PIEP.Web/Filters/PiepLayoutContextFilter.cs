using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using PIEP.BLL.Interfaces;
using PIEP.Web.Infrastructure;

namespace PIEP.Web.Filters;

public class PiepLayoutContextFilter : IAsyncActionFilter
{
    private readonly IDemoRoleAccessor _roleAccessor;
    private readonly IDemoContextService _demoContextService;
    private readonly IAuditAndEmailService _auditAndEmailService;

    public PiepLayoutContextFilter(
        IDemoRoleAccessor roleAccessor,
        IDemoContextService demoContextService,
        IAuditAndEmailService auditAndEmailService)
    {
        _roleAccessor = roleAccessor;
        _demoContextService = demoContextService;
        _auditAndEmailService = auditAndEmailService;
    }

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (context.Controller is Controller controller)
        {
            var currentUser = _roleAccessor.GetCurrentUser(context.HttpContext);
            var emails = await _auditAndEmailService.GetSimulatedEmailsAsync(null, context.HttpContext.RequestAborted);

            controller.ViewData["CurrentUser"] = currentUser;
            controller.ViewData["AllDemoRoles"] = _demoContextService.GetAllDemoRoles();
            controller.ViewData["SimulatedEmailCount"] = emails.Count;
        }

        await next();
    }
}
