using Microsoft.AspNetCore.Mvc;
using PIEP.DAL.Seed;
using PIEP.Web.Infrastructure;

namespace PIEP.Web.Controllers;

public class RoleController : Controller
{
    private readonly IDemoRoleAccessor _roleAccessor;
    private readonly PiepDataSeeder _seeder;

    public RoleController(IDemoRoleAccessor roleAccessor, PiepDataSeeder seeder)
    {
        _roleAccessor = roleAccessor;
        _seeder = seeder;
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Switch([FromForm] string role, [FromForm] string? returnUrl)
    {
        var updatedUser = _roleAccessor.SetCurrentRole(HttpContext, role);

        if (Request.Headers.XRequestedWith == "XMLHttpRequest")
        {
            return Json(new
            {
                success = true,
                role = updatedUser.RoleKey,
                roleLabel = updatedUser.RoleLabel,
                fullName = updatedUser.FullName,
                designation = updatedUser.Designation
            });
        }

        TempData["ToastMessage"] = $"Switched active persona to {updatedUser.RoleLabel} ({updatedUser.FullName}).";
        TempData["ToastType"] = "info";

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return LocalRedirect(returnUrl);
        }

        return RedirectToAction("Index", "Dashboard");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetDemoData(CancellationToken cancellationToken)
    {
        await _seeder.ResetAndReseedAsync(cancellationToken);
        _roleAccessor.SetCurrentRole(HttpContext, "ED_Projects");

        if (Request.Headers.XRequestedWith == "XMLHttpRequest")
        {
            return Json(new
            {
                success = true,
                message = "Demo data wiped and re-seeded with the 3 initial PFC power-sector proposals."
            });
        }

        TempData["ToastMessage"] = "Demo data reset complete! 3 fresh PFC power-sector proposals have been re-seeded in /App_Data/.";
        TempData["ToastType"] = "success";
        return RedirectToAction("Index", "Dashboard");
    }
}
