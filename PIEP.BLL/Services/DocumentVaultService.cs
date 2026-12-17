using PIEP.BLL.Interfaces;
using PIEP.DAL.Interfaces;
using PIEP.Models.Entities;
using PIEP.Models.Enums;
using PIEP.Models.ViewModels;

namespace PIEP.BLL.Services;

public class DocumentVaultService : IDocumentVaultService
{
    private readonly IProposalRepository _proposalRepo;
    private readonly IDocumentRepository _documentRepo;
    private readonly IBorrowerRepository _borrowerRepo;
    private readonly IAuditAndEmailService _auditAndEmail;

    public DocumentVaultService(
        IProposalRepository proposalRepo,
        IDocumentRepository documentRepo,
        IBorrowerRepository borrowerRepo,
        IAuditAndEmailService auditAndEmail)
    {
        _proposalRepo = proposalRepo;
        _documentRepo = documentRepo;
        _borrowerRepo = borrowerRepo;
        _auditAndEmail = auditAndEmail;
    }

    public bool CanRoleUploadCategory(DemoRole role, DocCategory category, out string ruleReason)
    {
        switch (category)
        {
            case DocCategory.LOAN_AGREEMENT:
                if (role == DemoRole.Legal_Officer)
                {
                    ruleReason = "Authorized: Legal Officer";
                    return true;
                }
                ruleReason = "RBAC Rule: Only LEGAL_OFFICER is authorized to upload LOAN_AGREEMENT documents. Switch Demo Role to Legal_Officer.";
                return false;

            case DocCategory.SANCTION_LETTER:
            case DocCategory.TRA_AGREEMENT:
                if (role == DemoRole.Project_Officer)
                {
                    ruleReason = "Authorized: Project Officer";
                    return true;
                }
                ruleReason = $"RBAC Rule: Only PROJECT_OFFICER is authorized to upload {category} documents. Switch Demo Role to Project_Officer.";
                return false;

            case DocCategory.AMENDMENT:
                if (role is DemoRole.Legal_Officer or DemoRole.Project_Officer or DemoRole.HOU or DemoRole.ED_Projects or DemoRole.ED_BDU)
                {
                    ruleReason = "Authorized: PFC Legal / Project / Management";
                    return true;
                }
                ruleReason = "RBAC Rule: Only PFC Legal/Project Officers, HOU, or ED can upload AMENDMENT documents.";
                return false;

            case DocCategory.DISBURSEMENT:
                if (role is DemoRole.Project_Officer or DemoRole.EA_Officer or DemoRole.HOU or DemoRole.ED_Projects or DemoRole.ED_BDU)
                {
                    ruleReason = "Authorized: PFC Officer";
                    return true;
                }
                ruleReason = "RBAC Rule: Only PFC Officers (Project/EA/HOU/ED) can upload DISBURSEMENT documents.";
                return false;

            case DocCategory.PROJECT_CONTRACT:
            case DocCategory.REVENUE_CONTRACT:
            case DocCategory.LIE_PMA_REPORT:
            case DocCategory.LFA_REPORT:
                if (role is DemoRole.BorrowerMaker or DemoRole.BorrowerChecker or DemoRole.Project_Officer or DemoRole.EA_Officer)
                {
                    ruleReason = "Authorized: Borrower or PFC Appraisal Officer";
                    return true;
                }
                ruleReason = $"RBAC Rule: {category} may be uploaded by Borrower (Maker/Checker) or Project/EA Officers.";
                return false;

            default:
                ruleReason = "Authorized";
                return true;
        }
    }

    public async Task<ProjectDocument> UploadVaultDocumentAsync(
        UploadVaultDocumentRequest request,
        UploadedFilePayload filePayload,
        DemoUserContext actor,
        string ipAddress,
        CancellationToken cancellationToken = default)
    {
        if (!CanRoleUploadCategory(actor.Role, request.DocCategory, out var ruleReason))
        {
            throw new UnauthorizedAccessException(ruleReason);
        }

        var proposal = await _proposalRepo.GetByIdAsync(request.ProposalId, cancellationToken).ConfigureAwait(false)
            ?? throw new KeyNotFoundException($"Proposal #{request.ProposalId} not found.");

        var uploaderRole = actor.IsPfcInternal
            ? actor.Role switch
            {
                DemoRole.Legal_Officer => DocumentUploaderRole.LEGAL_UNIT,
                DemoRole.EA_Officer => DocumentUploaderRole.EA_UNIT,
                _ => DocumentUploaderRole.PROJECT_UNIT
            }
            : DocumentUploaderRole.BORROWER;

        var doc = await _documentRepo.AddAsync(new ProjectDocument
        {
            ProposalId = proposal.ProposalId,
            DocCategory = request.DocCategory,
            PeriodOrRef = string.IsNullOrWhiteSpace(request.PeriodOrRef) ? "General" : request.PeriodOrRef.Trim(),
            Remarks = string.IsNullOrWhiteSpace(request.Remarks) ? $"{request.DocCategory} uploaded to Lifecycle Vault" : request.Remarks.Trim(),
            OriginalFileName = filePayload.OriginalFileName,
            StorageRelPath = filePayload.StorageRelPath,
            FileSizeBytes = filePayload.FileSizeBytes,
            Sha256Checksum = filePayload.Sha256Checksum,
            UploadedByRole = uploaderRole,
            UploadedById = actor.ActorId,
            UploadedByName = actor.FullName,
            UploadedOn = DateTime.UtcNow
        }, cancellationToken).ConfigureAwait(false);

        var propRef = proposal.ProposalNo ?? $"APP-#{proposal.ProposalId:D4}";
        await _auditAndEmail.LogAuditAsync(
            proposal.ProposalId,
            "PROJECT_DOCUMENTS",
            $"VAULT_UPLOAD_{request.DocCategory}",
            null,
            $"{doc.OriginalFileName} | Ref={doc.PeriodOrRef} | By={actor.RoleKey}",
            actor,
            ipAddress,
            cancellationToken).ConfigureAwait(false);

        var company = await _borrowerRepo.GetCompanyByIdAsync(proposal.CompanyId, cancellationToken).ConfigureAwait(false);
        var borrowerEmails = company?.Delegates.Where(d => d.IsActive).Select(d => d.EmailId).ToList();
        var toEmails = borrowerEmails is { Count: > 0 } ? string.Join(", ", borrowerEmails) : "borrower.desk@company.in";

        await _auditAndEmail.QueueSimulatedEmailAsync(
            proposal.ProposalId,
            propRef,
            actor.IsPfcInternal ? toEmails : "proj.officer@pfcindia.com, legal.unit@pfcindia.com",
            $"{actor.Email}, hou.projects@pfcindia.com",
            $"[PIEP Document Vault] {request.DocCategory} Uploaded ({doc.PeriodOrRef}) - {propRef}",
            $"<p><strong>{actor.FullName} ({actor.RoleLabel})</strong> uploaded <strong>{doc.OriginalFileName}</strong> under category <code>{request.DocCategory}</code> for <strong>{propRef}</strong>.</p>" +
            $"<p><strong>Period / Ref:</strong> {doc.PeriodOrRef}<br/><strong>Remarks:</strong> {doc.Remarks}</p>",
            "VAULT_DOCUMENT_UPLOADED",
            cancellationToken).ConfigureAwait(false);

        return doc;
    }

    public async Task<AmendmentRecord> AddAmendmentRecordAsync(
        AddAmendmentRequest request,
        UploadedFilePayload? letterFile,
        DemoUserContext actor,
        string ipAddress,
        CancellationToken cancellationToken = default)
    {
        if (!actor.IsPfcInternal)
            throw new UnauthorizedAccessException("Only PFC Officers (Legal / Project / HOU / ED) can record entries in the Amendments Register.");

        var proposal = await _proposalRepo.GetByIdAsync(request.ProposalId, cancellationToken).ConfigureAwait(false)
            ?? throw new KeyNotFoundException($"Proposal #{request.ProposalId} not found.");

        int? linkedDocId = null;
        if (letterFile is not null)
        {
            var uploaderRole = actor.Role == DemoRole.Legal_Officer
                ? DocumentUploaderRole.LEGAL_UNIT
                : DocumentUploaderRole.PROJECT_UNIT;

            var savedDoc = await _documentRepo.AddAsync(new ProjectDocument
            {
                ProposalId = proposal.ProposalId,
                DocCategory = DocCategory.AMENDMENT,
                PeriodOrRef = $"Amend #{proposal.Amendments.Count + 1} ({request.AmendmentDate:dd-MMM-yyyy})",
                Remarks = request.Particulars.Trim(),
                OriginalFileName = letterFile.OriginalFileName,
                StorageRelPath = letterFile.StorageRelPath,
                FileSizeBytes = letterFile.FileSizeBytes,
                Sha256Checksum = letterFile.Sha256Checksum,
                UploadedByRole = uploaderRole,
                UploadedById = actor.ActorId,
                UploadedByName = actor.FullName,
                UploadedOn = DateTime.UtcNow
            }, cancellationToken).ConfigureAwait(false);

            linkedDocId = savedDoc.DocId;
        }

        var nextId = proposal.Amendments.Count == 0 ? 1 : proposal.Amendments.Max(a => a.AmendmentId) + 1;
        var amendment = new AmendmentRecord
        {
            AmendmentId = nextId,
            ProposalId = proposal.ProposalId,
            AmendmentDate = request.AmendmentDate,
            Particulars = request.Particulars.Trim(),
            Remarks = (request.Remarks ?? string.Empty).Trim(),
            DocId = linkedDocId,
            CreatedByOfficer = actor.ActorId,
            CreatedByOfficerName = actor.FullName,
            CreatedOn = DateTime.UtcNow
        };

        proposal.Amendments.Add(amendment);
        await _proposalRepo.UpdateAsync(proposal, cancellationToken).ConfigureAwait(false);

        var propRef = proposal.ProposalNo ?? $"APP-#{proposal.ProposalId:D4}";
        await _auditAndEmail.LogAuditAsync(
            proposal.ProposalId,
            "AMENDMENT_RECORD",
            "AMENDMENT_ADDED",
            null,
            $"Amend #{amendment.AmendmentId} ({amendment.AmendmentDate:dd MMM yyyy}): {amendment.Particulars}",
            actor,
            ipAddress,
            cancellationToken).ConfigureAwait(false);

        var company = await _borrowerRepo.GetCompanyByIdAsync(proposal.CompanyId, cancellationToken).ConfigureAwait(false);
        var toEmails = company?.Delegates.Where(d => d.IsActive).Select(d => d.EmailId).ToList() is { Count: > 0 } list
            ? string.Join(", ", list)
            : "borrower.desk@company.in";

        await _auditAndEmail.QueueSimulatedEmailAsync(
            proposal.ProposalId,
            propRef,
            toEmails,
            $"{actor.Email}, legal.unit@pfcindia.com, proj.officer@pfcindia.com",
            $"[PIEP Amendments Register] Amendment #{amendment.AmendmentId} Logged - {propRef}",
            $"<p><strong>{actor.FullName} ({actor.RoleLabel})</strong> recorded Amendment #{amendment.AmendmentId} dated <strong>{amendment.AmendmentDate:dd MMM yyyy}</strong> for <strong>{propRef}</strong>.</p>" +
            $"<p><strong>Particulars:</strong> {amendment.Particulars}<br/><strong>Remarks:</strong> {amendment.Remarks}</p>",
            "AMENDMENT_RECORDED",
            cancellationToken).ConfigureAwait(false);

        return amendment;
    }
}
