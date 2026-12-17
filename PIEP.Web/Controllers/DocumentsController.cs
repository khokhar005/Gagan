using System.Text;
using Microsoft.AspNetCore.Mvc;
using PIEP.BLL.Interfaces;
using PIEP.DAL.Interfaces;
using PIEP.Models.Enums;
using PIEP.Models.ViewModels;
using PIEP.Web.Infrastructure;

namespace PIEP.Web.Controllers;

public class DocumentsController : Controller
{
    private readonly IDocumentRepository _documentRepo;
    private readonly IDocumentVaultService _vaultService;
    private readonly IDemoRoleAccessor _roleAccessor;
    private readonly ILocalFileStorageHelper _fileStorage;

    public DocumentsController(
        IDocumentRepository documentRepo,
        IDocumentVaultService vaultService,
        IDemoRoleAccessor roleAccessor,
        ILocalFileStorageHelper fileStorage)
    {
        _documentRepo = documentRepo;
        _vaultService = vaultService;
        _roleAccessor = roleAccessor;
        _fileStorage = fileStorage;
    }

    [HttpGet]
    public async Task<IActionResult> Download(int id, CancellationToken cancellationToken)
    {
        var doc = await _documentRepo.GetByIdAsync(id, cancellationToken);
        if (doc is null) return NotFound();

        var physicalPath = _fileStorage.ResolvePhysicalPath(doc.StorageRelPath);
        if (physicalPath is not null)
        {
            return PhysicalFile(physicalPath, "application/octet-stream", doc.OriginalFileName);
        }

        // Graceful POC preview artifact for seeded metadata-only documents
        var summary = $"PFC PIEP POC Seeded Document Metadata\r\n" +
                      $"=====================================\r\n" +
                      $"Document ID : {doc.DocId}\r\n" +
                      $"Proposal ID : {doc.ProposalId}\r\n" +
                      $"Category    : {doc.DocCategory}\r\n" +
                      $"Period/Ref  : {doc.PeriodOrRef}\r\n" +
                      $"File Name   : {doc.OriginalFileName}\r\n" +
                      $"Uploaded By : {doc.UploadedByName} ({doc.UploadedByRole})\r\n" +
                      $"Uploaded On : {doc.UploadedOn:O}\r\n" +
                      $"SHA-256     : {doc.Sha256Checksum}\r\n" +
                      $"Remarks     : {doc.Remarks}\r\n";

        var bytes = Encoding.UTF8.GetBytes(summary);
        return File(bytes, "text/plain", $"{Path.GetFileNameWithoutExtension(doc.OriginalFileName)}_metadata.txt");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(LocalFileStorageHelper.MaxFileSizeBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = LocalFileStorageHelper.MaxFileSizeBytes)]
    public async Task<IActionResult> UploadVault(
        [FromForm] UploadVaultDocumentRequest request,
        IFormFile file,
        CancellationToken cancellationToken)
    {
        var actor = _roleAccessor.GetCurrentUser(HttpContext);

        // Pre-validate RBAC BEFORE writing file to disk
        if (!_vaultService.CanRoleUploadCategory(actor.Role, request.DocCategory, out var ruleReason))
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { success = false, message = ruleReason });
        }

        if (file is null || file.Length == 0)
            return BadRequest(new { success = false, message = "Please select a document file to upload." });

        try
        {
            var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";
            var payload = await _fileStorage.SaveProposalFileAsync(
                request.ProposalId,
                file,
                request.DocCategory,
                request.PeriodOrRef,
                request.Remarks,
                cancellationToken);

            var savedDoc = await _vaultService.UploadVaultDocumentAsync(request, payload, actor, ip, cancellationToken);

            return Json(new
            {
                success = true,
                message = $"{savedDoc.OriginalFileName} uploaded under {savedDoc.DocCategory} ({savedDoc.PeriodOrRef}).",
                document = savedDoc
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

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(LocalFileStorageHelper.MaxFileSizeBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = LocalFileStorageHelper.MaxFileSizeBytes)]
    public async Task<IActionResult> AddAmendment(
        [FromForm] AddAmendmentRequest request,
        IFormFile? letterFile,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            var errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage);
            return BadRequest(new { success = false, message = string.Join(" ", errors) });
        }

        var actor = _roleAccessor.GetCurrentUser(HttpContext);
        if (!actor.IsPfcInternal)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { success = false, message = "Only PFC Officers can record entries in the Amendments Register." });
        }

        try
        {
            var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";
            UploadedFilePayload? letterPayload = null;
            if (letterFile is not null && letterFile.Length > 0)
            {
                letterPayload = await _fileStorage.SaveProposalFileAsync(
                    request.ProposalId,
                    letterFile,
                    DocCategory.AMENDMENT,
                    $"Amendment ({request.AmendmentDate:dd-MMM-yyyy})",
                    request.Particulars,
                    cancellationToken);
            }

            var amendment = await _vaultService.AddAmendmentRecordAsync(request, letterPayload, actor, ip, cancellationToken);

            return Json(new
            {
                success = true,
                message = $"Amendment #{amendment.AmendmentId} recorded in Amendments Register.",
                amendment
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
