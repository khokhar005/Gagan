using Microsoft.AspNetCore.Mvc;
using PIEP.BLL.Interfaces;
using PIEP.Models.Enums;
using PIEP.Models.ViewModels;
using PIEP.Web.Infrastructure;

namespace PIEP.Web.Controllers;

public class ProposalsController : Controller
{
    private readonly IDashboardService _dashboardService;
    private readonly IBorrowerOnboardingService _onboardingService;
    private readonly IWorkflowService _workflowService;
    private readonly IDemoRoleAccessor _roleAccessor;
    private readonly ILocalFileStorageHelper _fileStorage;

    public ProposalsController(
        IDashboardService dashboardService,
        IBorrowerOnboardingService onboardingService,
        IWorkflowService workflowService,
        IDemoRoleAccessor roleAccessor,
        ILocalFileStorageHelper fileStorage)
    {
        _dashboardService = dashboardService;
        _onboardingService = onboardingService;
        _workflowService = workflowService;
        _roleAccessor = roleAccessor;
        _fileStorage = fileStorage;
    }

    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        var currentUser = _roleAccessor.GetCurrentUser(HttpContext);
        var companies = await _onboardingService.GetAllCompaniesAsync(cancellationToken);

        var vm = new CreateLoanProposalViewModel
        {
            Companies = companies.Where(c => c.IsActive).ToList(),
            CurrentUser = currentUser,
            CompanyId = companies.FirstOrDefault()?.CompanyId ?? 0
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(LocalFileStorageHelper.MaxFileSizeBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = LocalFileStorageHelper.MaxFileSizeBytes)]
    public async Task<IActionResult> Create(
        CreateLoanProposalViewModel model,
        List<IFormFile>? applicationFormFiles,
        List<IFormFile>? dprFiles,
        List<IFormFile>? ppaFiles,
        List<IFormFile>? fsaFiles,
        List<IFormFile>? approvalFiles,
        CancellationToken cancellationToken)
    {
        var currentUser = _roleAccessor.GetCurrentUser(HttpContext);
        model.Companies = (await _onboardingService.GetAllCompaniesAsync(cancellationToken))
            .Where(c => c.IsActive).ToList();
        model.CurrentUser = currentUser;

        // Recompute AmountSoughtCr from AmountSoughtDetails grid if populated
        if (model.AmountSoughtDetails is { Count: > 0 })
        {
            var gridTotal = model.AmountSoughtDetails
                .Where(x => x.AmountSoughtInCurrency > 0)
                .Sum(x => x.AmountInrCr > 0
                    ? x.AmountInrCr
                    : Math.Round(x.AmountSoughtInCurrency * (x.ExchangeRate > 0 ? x.ExchangeRate : 1m), 2));

            if (gridTotal > 0)
            {
                model.AmountSoughtCr = gridTotal;
                ModelState.Remove(nameof(model.AmountSoughtCr));
            }
        }

        if (model.AmountSoughtCr > model.ProposalCostCr && model.ProposalCostCr > 0)
        {
            ModelState.AddModelError(nameof(model.AmountSoughtCr), "Total Amount Sought (Cr.) cannot exceed Project/Proposal Cost (Cr.).");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";
            var (proposal, _) = await _workflowService.CreateLoanProposalAsync(
                model,
                currentUser,
                ip,
                cancellationToken);

            // Persist initial multi-file uploads into /App_Data/Uploads/{ProposalId}/
            var uploadedPayloads = new List<UploadedFilePayload>();
            var categoryBatches = new (DocCategory Category, List<IFormFile>? Files)[]
            {
                (DocCategory.APPLICATION_FORM, applicationFormFiles),
                (DocCategory.DPR, dprFiles),
                (DocCategory.PPA, ppaFiles),
                (DocCategory.FSA, fsaFiles),
                (DocCategory.APPROVALS, approvalFiles)
            };

            foreach (var (category, files) in categoryBatches)
            {
                if (files is null) continue;
                foreach (var file in files.Where(f => f.Length > 0))
                {
                    var payload = await _fileStorage.SaveProposalFileAsync(
                        proposal.ProposalId,
                        file,
                        category,
                        "Initial Application",
                        $"Uploaded during Loan Application submission ({category})",
                        cancellationToken);
                    uploadedPayloads.Add(payload);
                }
            }

            // Persist Other 1 through Other 10 multi-file upload slots
            for (var slot = 1; slot <= 10; slot++)
            {
                var fieldName = $"otherFiles_{slot}";
                var slotFiles = Request.Form.Files.GetFiles(fieldName);
                if (slotFiles.Count == 0) continue;

                var customLabel = Request.Form[$"otherLabel_{slot}"].ToString().Trim();
                var periodRef = string.IsNullOrWhiteSpace(customLabel)
                    ? $"Other {slot}"
                    : $"Other {slot}: {customLabel}";
                var remarks = string.IsNullOrWhiteSpace(customLabel)
                    ? $"Uploaded under Other {slot} in New Loan Application"
                    : customLabel;

                foreach (var file in slotFiles.Where(f => f.Length > 0))
                {
                    var payload = await _fileStorage.SaveProposalFileAsync(
                        proposal.ProposalId,
                        file,
                        DocCategory.OTHER,
                        periodRef,
                        remarks,
                        cancellationToken);
                    uploadedPayloads.Add(payload);
                }
            }

            if (uploadedPayloads.Count > 0)
            {
                await _workflowService.RegisterProposalDocumentsAsync(
                    proposal.ProposalId,
                    uploadedPayloads,
                    currentUser,
                    ip,
                    cancellationToken);
            }

            var routingInfo = model.TechnologyType switch
            {
                TechnologyType.NEW_TECH_BDU => "Auto-routed to ED (BDU)",
                TechnologyType.SOLAR_WIND => "Auto-routed to ED (Projects) with Online FASC Flag = Y",
                _ => "Auto-routed to ED (Projects)"
            };

            TempData["SuccessMessage"] =
                $"Loan Proposal #{proposal.ProposalId} submitted successfully! {routingInfo}. {uploadedPayloads.Count} document(s) uploaded to /App_Data/Uploads/{proposal.ProposalId}/.";

            return RedirectToAction(nameof(Details), new { id = proposal.ProposalId });
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var currentUser = _roleAccessor.GetCurrentUser(HttpContext);
        var model = await _dashboardService.GetProposalDetailAsync(id, currentUser, cancellationToken);
        if (model is null)
        {
            return NotFound();
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignOfficer([FromBody] AssignOfficerRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var actor = _roleAccessor.GetCurrentUser(HttpContext);
            var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";
            var (proposal, assignment) = await _workflowService.AssignOfficerAsync(request, actor, ip, cancellationToken);

            return Json(new
            {
                success = true,
                message = $"{assignment.OfficerName} marked as {assignment.AssignedRole}. Current Stage: {proposal.CurrentStage}.",
                currentStage = proposal.CurrentStage.ToString(),
                assignment
            });
        }
        catch (Exception ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SubmitUnitReview([FromBody] SubmitUnitReviewRequest request, CancellationToken cancellationToken)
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
            var (proposal, proposalNo, message) = await _workflowService.SubmitUnitReviewAsync(
                request.ProposalId,
                request.UnitType,
                request.ReviewStatus,
                request.Remarks,
                actor,
                ip,
                cancellationToken);

            return Json(new
            {
                success = true,
                message,
                proposalNo,
                currentStage = proposal.CurrentStage.ToString()
            });
        }
        catch (Exception ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AdvanceStage([FromBody] AdvanceStageRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var actor = _roleAccessor.GetCurrentUser(HttpContext);
            var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";
            var proposal = await _workflowService.AdvanceProposalStageAsync(request, actor, ip, cancellationToken);

            return Json(new
            {
                success = true,
                message = $"Proposal stage updated to {proposal.CurrentStage}.",
                currentStage = proposal.CurrentStage.ToString(),
                loanNo = proposal.LoanNo
            });
        }
        catch (Exception ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TransferOfficer([FromBody] TransferOfficerRequest request, CancellationToken cancellationToken)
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
            var (success, status) = await _workflowService.TransferOfficerRightsAsync(
                request.ProposalId,
                request.OldOfficerId,
                request.NewOfficerId,
                request.AssignedRole,
                request.HandoverRemarks,
                actor,
                ip,
                cancellationToken);

            return Json(new
            {
                success,
                status,
                message = $"Officer Handover ({request.AssignedRole}) completed successfully. Historical assignment & audit trail preserved."
            });
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { success = false, message = ex.Message });
        }
        catch (Exception ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
    }
}
