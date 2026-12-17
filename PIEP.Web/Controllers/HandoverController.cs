using Microsoft.AspNetCore.Mvc;
using PIEP.BLL.Interfaces;
using PIEP.Web.Infrastructure;

namespace PIEP.Web.Controllers;

public class HandoverController : Controller
{
    private readonly IDashboardService _dashboardService;
    private readonly IDemoRoleAccessor _roleAccessor;

    public HandoverController(IDashboardService dashboardService, IDemoRoleAccessor roleAccessor)
    {
        _dashboardService = dashboardService;
        _roleAccessor = roleAccessor;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var currentUser = _roleAccessor.GetCurrentUser(HttpContext);
        var model = await _dashboardService.GetHandoverConsoleAsync(currentUser, cancellationToken);
        return View(model);
    }
}
