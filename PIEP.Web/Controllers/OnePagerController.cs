using Microsoft.AspNetCore.Mvc;
using PIEP.BLL.Interfaces;
using PIEP.Web.Infrastructure;

namespace PIEP.Web.Controllers;

public class OnePagerController : Controller
{
    private readonly IDashboardService _dashboardService;
    private readonly IDemoRoleAccessor _roleAccessor;

    public OnePagerController(IDashboardService dashboardService, IDemoRoleAccessor roleAccessor)
    {
        _dashboardService = dashboardService;
        _roleAccessor = roleAccessor;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? search, CancellationToken cancellationToken)
    {
        var currentUser = _roleAccessor.GetCurrentUser(HttpContext);
        var model = await _dashboardService.GetCentralOnePagerPageAsync(search, currentUser, cancellationToken);
        return View(model);
    }
}
