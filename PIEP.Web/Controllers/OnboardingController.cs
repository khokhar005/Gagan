using Microsoft.AspNetCore.Mvc;
using PIEP.BLL.Interfaces;
using PIEP.Models.ViewModels;
using PIEP.Web.Infrastructure;

namespace PIEP.Web.Controllers;

public class OnboardingController : Controller
{
    private readonly IBorrowerOnboardingService _onboardingService;
    private readonly IDemoRoleAccessor _roleAccessor;

    public OnboardingController(
        IBorrowerOnboardingService onboardingService,
        IDemoRoleAccessor roleAccessor)
    {
        _onboardingService = onboardingService;
        _roleAccessor = roleAccessor;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int? companyId, CancellationToken cancellationToken)
    {
        var currentUser = _roleAccessor.GetCurrentUser(HttpContext);
        var companies = await _onboardingService.GetAllCompaniesAsync(cancellationToken);
        var selected = companyId.HasValue
            ? companies.FirstOrDefault(c => c.CompanyId == companyId.Value) ?? companies.FirstOrDefault()
            : companies.FirstOrDefault();

        var vm = new OnboardingViewModel
        {
            Companies = companies,
            SelectedCompany = selected,
            CurrentUser = currentUser
        };

        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> CompanyData(int companyId, CancellationToken cancellationToken)
    {
        var company = await _onboardingService.GetCompanyByIdAsync(companyId, cancellationToken);
        if (company is null)
            return NotFound(new { success = false, message = "Borrower company not found." });

        return Json(new { success = true, company });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveCompany([FromBody] SaveCompanyRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            var errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage);
            return BadRequest(new { success = false, message = string.Join(" ", errors) });
        }

        try
        {
            var actor = _roleAccessor.GetCurrentUser(HttpContext);
            var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";
            var saved = await _onboardingService.SaveCompanyAsync(request, actor, ip, cancellationToken);
            var allCompanies = await _onboardingService.GetAllCompaniesAsync(cancellationToken);

            return Json(new
            {
                success = true,
                message = request.CompanyId == 0
                    ? $"Company '{saved.CompanyName}' onboarded successfully."
                    : $"Company profile '{saved.CompanyName}' updated.",
                company = saved,
                companies = allCompanies.Select(c => new { c.CompanyId, c.CompanyName, c.Sector, c.StateName, c.IsActive })
            });
        }
        catch (Exception ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveUser([FromBody] SaveBorrowerUserRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            var errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage);
            return BadRequest(new { success = false, message = string.Join(" ", errors) });
        }

        try
        {
            var actor = _roleAccessor.GetCurrentUser(HttpContext);
            var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";
            var (company, user) = await _onboardingService.SaveBorrowerUserAsync(request, actor, ip, cancellationToken);

            return Json(new
            {
                success = true,
                message = request.UserId == 0
                    ? $"Official '{user.FullName}' ({user.RoleType}) added to {company.CompanyName}."
                    : $"Official '{user.FullName}' updated.",
                company,
                user
            });
        }
        catch (Exception ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleUserStatus([FromBody] ToggleBorrowerUserRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var actor = _roleAccessor.GetCurrentUser(HttpContext);
            var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";
            var (company, user) = await _onboardingService.ToggleBorrowerUserStatusAsync(request, actor, ip, cancellationToken);

            return Json(new
            {
                success = true,
                message = $"Official '{user.FullName}' is now {(user.IsActive ? "Active" : "Deactivated")}.",
                company,
                user
            });
        }
        catch (Exception ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
    }
}
