using Microsoft.AspNetCore.Mvc;
using PIEP.BLL.Interfaces;
using PIEP.Models.Enums;
using PIEP.Models.ViewModels;
using PIEP.Web.Infrastructure;

namespace PIEP.Web.Controllers;

public class QueriesController : Controller
{
    private readonly IQueryWorkflowService _queryWorkflowService;
    private readonly IDemoRoleAccessor _roleAccessor;
    private readonly ILocalFileStorageHelper _fileStorage;

    public QueriesController(
        IQueryWorkflowService queryWorkflowService,
        IDemoRoleAccessor roleAccessor,
        ILocalFileStorageHelper fileStorage)
    {
        _queryWorkflowService = queryWorkflowService;
        _roleAccessor = roleAccessor;
        _fileStorage = fileStorage;
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(LocalFileStorageHelper.MaxFileSizeBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = LocalFileStorageHelper.MaxFileSizeBytes)]
    public async Task<IActionResult> Raise(
        [FromForm] RaiseQueryRequest request,
        List<IFormFile>? queryFiles,
        List<string>? queryFileRemarks,
        IFormFile? queryLetterFile,
        CancellationToken cancellationToken)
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

            var uploadedFiles = new List<UploadedFilePayload>();

            if (queryFiles is { Count: > 0 })
            {
                for (var i = 0; i < queryFiles.Count; i++)
                {
                    var file = queryFiles[i];
                    if (file is null || file.Length == 0) continue;

                    var fileRemark = (queryFileRemarks is not null && i < queryFileRemarks.Count && !string.IsNullOrWhiteSpace(queryFileRemarks[i]))
                        ? queryFileRemarks[i].Trim()
                        : (string.IsNullOrWhiteSpace(request.Remarks) ? request.SubjectLine : request.Remarks.Trim());

                    var payload = await _fileStorage.SaveProposalFileAsync(
                        request.ProposalId,
                        file,
                        DocCategory.QUERY_LETTER,
                        $"{request.StageName} Query Attachment #{uploadedFiles.Count + 1}",
                        fileRemark,
                        cancellationToken);
                    uploadedFiles.Add(payload);
                }
            }

            if (queryLetterFile is not null && queryLetterFile.Length > 0)
            {
                var payload = await _fileStorage.SaveProposalFileAsync(
                    request.ProposalId,
                    queryLetterFile,
                    DocCategory.QUERY_LETTER,
                    $"{request.StageName} Query Letter",
                    string.IsNullOrWhiteSpace(request.Remarks) ? request.SubjectLine : request.Remarks.Trim(),
                    cancellationToken);
                uploadedFiles.Add(payload);
            }

            var thread = await _queryWorkflowService.RaiseQueryAsync(request, uploadedFiles, actor, ip, cancellationToken);

            return Json(new
            {
                success = true,
                message = $"Query #{thread.ThreadId} ({thread.RequestType}) raised with {uploadedFiles.Count} attachment(s) and notification queued to Borrower.",
                threadId = thread.ThreadId,
                attachmentCount = uploadedFiles.Count
            });
        }
        catch (Exception ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(LocalFileStorageHelper.MaxFileSizeBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = LocalFileStorageHelper.MaxFileSizeBytes)]
    public async Task<IActionResult> MakerDraft(
        [FromForm] MakerDraftBatchRequest request,
        List<IFormFile>? batchFiles,
        CancellationToken cancellationToken)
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

            var attachments = new List<UploadedFilePayload>();
            if (batchFiles is not null)
            {
                foreach (var file in batchFiles.Where(f => f.Length > 0))
                {
                    var saved = await _fileStorage.SaveProposalFileAsync(
                        request.ProposalId,
                        file,
                        DocCategory.APPROVALS,
                        $"Query #{request.ThreadId} Response",
                        request.ResponseRemarks,
                        cancellationToken);
                    attachments.Add(saved);
                }
            }

            var (thread, batch) = await _queryWorkflowService.SaveMakerDraftBatchAsync(
                request, attachments, actor, ip, cancellationToken);

            var statusMsg = batch.BatchStatus == BatchStatus.PENDING_CHECKER
                ? $"Batch #{batch.BatchNo} sent to Borrower Checker (CHECKER_AUTH) for digital e-Sign & submission."
                : $"Batch #{batch.BatchNo} saved as Maker Draft ({attachments.Count} file(s) attached).";

            return Json(new
            {
                success = true,
                message = statusMsg,
                threadId = thread.ThreadId,
                batchId = batch.BatchId,
                batchStatus = batch.BatchStatus.ToString()
            });
        }
        catch (Exception ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CheckerSign([FromBody] CheckerSignBatchRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var actor = _roleAccessor.GetCurrentUser(HttpContext);
            var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";

            var (thread, batch) = await _queryWorkflowService.CheckerSignAndSubmitBatchAsync(request, actor, ip, cancellationToken);

            return Json(new
            {
                success = true,
                message = $"Batch #{batch.BatchNo} digitally signed ({batch.ESignHash}) and formally submitted to PFC!",
                eSignHash = batch.ESignHash,
                threadStatus = thread.ThreadStatus.ToString()
            });
        }
        catch (Exception ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> OfficerReview([FromBody] OfficerReviewBatchRequest request, CancellationToken cancellationToken)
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

            var (thread, batch) = await _queryWorkflowService.OfficerReviewBatchAsync(request, actor, ip, cancellationToken);

            var msg = request.AcceptAndLog
                ? $"Batch #{batch.BatchNo} ACCEPTED & LOGGED. Query #{thread.ThreadId} is now closed."
                : $"Batch #{batch.BatchNo} returned for CLARIFICATION. Borrower Maker can now prepare Batch #{batch.BatchNo + 1}.";

            return Json(new
            {
                success = true,
                message = msg,
                threadStatus = thread.ThreadStatus.ToString(),
                batchStatus = batch.BatchStatus.ToString()
            });
        }
        catch (Exception ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
    }
}
