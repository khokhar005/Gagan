using PIEP.BLL.Interfaces;
using PIEP.DAL.Interfaces;
using PIEP.Models.Entities;
using PIEP.Models.Enums;
using PIEP.Models.ViewModels;

namespace PIEP.BLL.Services;

public class QueryWorkflowService : IQueryWorkflowService
{
    private readonly IProposalRepository _proposalRepo;
    private readonly IQueryRepository _queryRepo;
    private readonly IDocumentRepository _documentRepo;
    private readonly IBorrowerRepository _borrowerRepo;
    private readonly IWorkflowService _workflowService;
    private readonly IAuditAndEmailService _auditAndEmail;

    public QueryWorkflowService(
        IProposalRepository proposalRepo,
        IQueryRepository queryRepo,
        IDocumentRepository documentRepo,
        IBorrowerRepository borrowerRepo,
        IWorkflowService workflowService,
        IAuditAndEmailService auditAndEmail)
    {
        _proposalRepo = proposalRepo;
        _queryRepo = queryRepo;
        _documentRepo = documentRepo;
        _borrowerRepo = borrowerRepo;
        _workflowService = workflowService;
        _auditAndEmail = auditAndEmail;
    }

    public async Task<InfoRequestThread> RaiseQueryAsync(
        RaiseQueryRequest request,
        List<UploadedFilePayload>? queryFiles,
        DemoUserContext actor,
        string ipAddress,
        CancellationToken cancellationToken = default)
    {
        if (!actor.IsPfcInternal)
            throw new UnauthorizedAccessException("Only PFC internal officers can raise formal Information Request queries.");

        var proposal = await _proposalRepo.GetByIdAsync(request.ProposalId, cancellationToken).ConfigureAwait(false)
            ?? throw new KeyNotFoundException($"Proposal #{request.ProposalId} not found.");

        var thread = new InfoRequestThread
        {
            ProposalId = proposal.ProposalId,
            StageName = request.StageName,
            RequestType = request.RequestType,
            SubjectLine = request.SubjectLine.Trim(),
            QueryText = request.QueryText.Trim(),
            Remarks = string.IsNullOrWhiteSpace(request.Remarks) ? null : request.Remarks.Trim(),
            RaisedByOfficer = actor.ActorId,
            RaisedByOfficerName = actor.FullName,
            ThreadStatus = ThreadStatus.OPEN,
            DueDate = request.DueDate ?? DateTime.UtcNow.AddDays(7),
            CreatedOn = DateTime.UtcNow
        };

        var savedThread = await _queryRepo.AddAsync(thread, cancellationToken).ConfigureAwait(false);

        var uploadedCount = 0;
        if (queryFiles is { Count: > 0 })
        {
            var uploaderRole = actor.Role switch
            {
                DemoRole.EA_Officer => DocumentUploaderRole.EA_UNIT,
                DemoRole.Legal_Officer => DocumentUploaderRole.LEGAL_UNIT,
                _ => DocumentUploaderRole.PROJECT_UNIT
            };

            foreach (var file in queryFiles)
            {
                uploadedCount++;
                await _documentRepo.AddAsync(new ProjectDocument
                {
                    ProposalId = proposal.ProposalId,
                    ThreadId = savedThread.ThreadId,
                    DocCategory = DocCategory.QUERY_LETTER,
                    PeriodOrRef = string.IsNullOrWhiteSpace(file.PeriodOrRef)
                        ? $"Query #{savedThread.ThreadId} / File {uploadedCount}"
                        : file.PeriodOrRef.Trim(),
                    Remarks = string.IsNullOrWhiteSpace(file.Remarks)
                        ? (savedThread.Remarks ?? $"Official query attachment for {savedThread.SubjectLine}")
                        : file.Remarks.Trim(),
                    OriginalFileName = file.OriginalFileName,
                    StorageRelPath = file.StorageRelPath,
                    FileSizeBytes = file.FileSizeBytes,
                    Sha256Checksum = file.Sha256Checksum,
                    UploadedByRole = uploaderRole,
                    UploadedById = actor.ActorId,
                    UploadedByName = actor.FullName,
                    UploadedOn = DateTime.UtcNow
                }, cancellationToken).ConfigureAwait(false);
            }
        }

        var propRef = proposal.ProposalNo ?? $"APP-#{proposal.ProposalId:D4}";
        await _auditAndEmail.LogAuditAsync(
            proposal.ProposalId,
            "INFO_REQUEST_THREAD",
            "QUERY_RAISED",
            null,
            $"Thread #{savedThread.ThreadId} [{savedThread.StageName}/{savedThread.RequestType}]: {savedThread.SubjectLine} | Attachments={uploadedCount}",
            actor,
            ipAddress,
            cancellationToken).ConfigureAwait(false);

        var borrowerEmails = await GetBorrowerContactEmailsAsync(proposal.CompanyId, cancellationToken).ConfigureAwait(false);
        var remarksHtml = string.IsNullOrWhiteSpace(savedThread.Remarks)
            ? string.Empty
            : $"<p><strong>Additional Remarks:</strong> {savedThread.Remarks}</p>";

        await _auditAndEmail.QueueSimulatedEmailAsync(
            proposal.ProposalId,
            propRef,
            borrowerEmails,
            $"{actor.Email}, hou.projects@pfcindia.com",
            $"[PIEP Query #{savedThread.ThreadId}] {savedThread.RequestType} Raised ({savedThread.StageName}) - {propRef}",
            $"<p><strong>{actor.FullName} ({actor.RoleLabel})</strong> raised an information request on <strong>{propRef} - {proposal.ProjectName}</strong>.</p>" +
            $"<p><strong>Subject:</strong> {savedThread.SubjectLine}<br/><strong>Due Date:</strong> {savedThread.DueDate:dd MMM yyyy}<br/><strong>Attached Files:</strong> {uploadedCount}</p>" +
            $"<p>{savedThread.QueryText}</p>" +
            remarksHtml +
            $"<p class=\"mb-0\"><em>Action Required: Borrower Maker to prepare response batch and Borrower Checker (Auth Signatory) to digitally sign &amp; submit.</em></p>",
            "QUERY_RAISED",
            cancellationToken).ConfigureAwait(false);

        return savedThread;
    }

    public async Task<(InfoRequestThread Thread, SubmissionBatch Batch)> SaveMakerDraftBatchAsync(
        MakerDraftBatchRequest request,
        List<UploadedFilePayload> attachments,
        DemoUserContext actor,
        string ipAddress,
        CancellationToken cancellationToken = default)
    {
        if (actor.Role != DemoRole.BorrowerMaker)
            throw new UnauthorizedAccessException("Maker–Checker Policy: Only Borrower MAKER can draft and prepare response batches. Switch Demo Role to BorrowerMaker.");

        var proposal = await _proposalRepo.GetByIdAsync(request.ProposalId, cancellationToken).ConfigureAwait(false)
            ?? throw new KeyNotFoundException($"Proposal #{request.ProposalId} not found.");

        var thread = await _queryRepo.GetByIdAsync(request.ThreadId, cancellationToken).ConfigureAwait(false)
            ?? throw new KeyNotFoundException($"Query thread #{request.ThreadId} not found.");

        if (thread.ThreadStatus == ThreadStatus.ACCEPTED_LOGGED)
            throw new InvalidOperationException("This query thread has already been Accepted & Logged.");

        if (thread.ThreadStatus == ThreadStatus.BORROWER_SUBMITTED)
            throw new InvalidOperationException("A signed submission batch is currently awaiting PFC Officer review.");

        SubmissionBatch batch;
        if (request.BatchId.HasValue && request.BatchId.Value > 0)
        {
            batch = thread.Batches.FirstOrDefault(b => b.BatchId == request.BatchId.Value)
                ?? throw new KeyNotFoundException($"Batch #{request.BatchId.Value} not found.");

            if (batch.BatchStatus is not (BatchStatus.MAKER_DRAFT or BatchStatus.PENDING_CHECKER))
                throw new InvalidOperationException("Only draft or pending-checker batches can be edited by Maker.");

            batch.ResponseRemarks = request.ResponseRemarks.Trim();
            batch.IsPhysicalSub = request.IsPhysicalSub;
            batch.MakerSavedOn = DateTime.UtcNow;
            batch.BatchStatus = request.SendToChecker ? BatchStatus.PENDING_CHECKER : BatchStatus.MAKER_DRAFT;
        }
        else
        {
            var nextBatchId = thread.Batches.Count == 0 ? 1 : thread.Batches.Max(b => b.BatchId) + 1;
            var nextBatchNo = thread.Batches.Count == 0 ? 1 : thread.Batches.Max(b => b.BatchNo) + 1;
            batch = new SubmissionBatch
            {
                BatchId = nextBatchId,
                ThreadId = thread.ThreadId,
                BatchNo = nextBatchNo,
                ResponseRemarks = request.ResponseRemarks.Trim(),
                IsPhysicalSub = request.IsPhysicalSub,
                MakerUserId = actor.ActorId,
                MakerName = actor.FullName,
                MakerSavedOn = DateTime.UtcNow,
                BatchStatus = request.SendToChecker ? BatchStatus.PENDING_CHECKER : BatchStatus.MAKER_DRAFT
            };
            thread.Batches.Add(batch);
        }

        // Persist uploaded batch documents
        foreach (var file in attachments)
        {
            var savedDoc = await _documentRepo.AddAsync(new ProjectDocument
            {
                ProposalId = proposal.ProposalId,
                ThreadId = thread.ThreadId,
                BatchId = batch.BatchId,
                DocCategory = file.DocCategory == DocCategory.OTHER ? DocCategory.APPROVALS : file.DocCategory,
                PeriodOrRef = $"Query #{thread.ThreadId} / Batch #{batch.BatchNo}",
                Remarks = $"Maker submission attachment for {thread.SubjectLine}",
                OriginalFileName = file.OriginalFileName,
                StorageRelPath = file.StorageRelPath,
                FileSizeBytes = file.FileSizeBytes,
                Sha256Checksum = file.Sha256Checksum,
                UploadedByRole = DocumentUploaderRole.BORROWER,
                UploadedById = actor.ActorId,
                UploadedByName = actor.FullName,
                UploadedOn = DateTime.UtcNow
            }, cancellationToken).ConfigureAwait(false);

            batch.AttachedDocIds.Add(savedDoc.DocId);
        }

        await _queryRepo.UpdateAsync(thread, cancellationToken).ConfigureAwait(false);

        var propRef = proposal.ProposalNo ?? $"APP-#{proposal.ProposalId:D4}";
        var actionName = request.SendToChecker ? "MAKER_SENT_TO_CHECKER" : "MAKER_DRAFT_SAVED";

        await _auditAndEmail.LogAuditAsync(
            proposal.ProposalId,
            "SUBMISSION_BATCH",
            actionName,
            null,
            $"Thread #{thread.ThreadId} Batch #{batch.BatchNo} ({batch.BatchStatus}) | PhysicalSub={(batch.IsPhysicalSub ? "Y" : "N")} | Files={attachments.Count}",
            actor,
            ipAddress,
            cancellationToken).ConfigureAwait(false);

        if (request.SendToChecker)
        {
            var checkerEmail = await GetBorrowerCheckerEmailAsync(proposal.CompanyId, cancellationToken).ConfigureAwait(false);
            await _auditAndEmail.QueueSimulatedEmailAsync(
                proposal.ProposalId,
                propRef,
                checkerEmail,
                actor.Email,
                $"[PIEP Action Required: e-Sign] Batch #{batch.BatchNo} Ready for Checker Approval - Query #{thread.ThreadId}",
                $"<p><strong>{actor.FullName} (Borrower Maker)</strong> has prepared Response Batch #{batch.BatchNo} for <strong>Query #{thread.ThreadId}: {thread.SubjectLine}</strong> ({propRef}).</p>" +
                $"<p><strong>Physical Copy Submitted:</strong> {(batch.IsPhysicalSub ? "Yes" : "No")} | <strong>Attachments:</strong> {batch.AttachedDocIds.Count} file(s).</p>" +
                $"<p>Please review and digitally acknowledge (e-Sign) to formally submit to PFC.</p>",
                actionName,
                cancellationToken).ConfigureAwait(false);
        }

        return (thread, batch);
    }

    public async Task<(InfoRequestThread Thread, SubmissionBatch Batch)> CheckerSignAndSubmitBatchAsync(
        CheckerSignBatchRequest request,
        DemoUserContext actor,
        string ipAddress,
        CancellationToken cancellationToken = default)
    {
        if (actor.Role != DemoRole.BorrowerChecker)
            throw new UnauthorizedAccessException("Maker–Checker Policy: Only Borrower CHECKER_AUTH (Auth Signatory) can digitally sign and submit to PFC. Switch Demo Role to BorrowerChecker.");

        var proposal = await _proposalRepo.GetByIdAsync(request.ProposalId, cancellationToken).ConfigureAwait(false)
            ?? throw new KeyNotFoundException($"Proposal #{request.ProposalId} not found.");

        var thread = await _queryRepo.GetByIdAsync(request.ThreadId, cancellationToken).ConfigureAwait(false)
            ?? throw new KeyNotFoundException($"Query thread #{request.ThreadId} not found.");

        var batch = thread.Batches.FirstOrDefault(b => b.BatchId == request.BatchId)
            ?? throw new KeyNotFoundException($"Batch #{request.BatchId} not found.");

        if (batch.BatchStatus is not (BatchStatus.PENDING_CHECKER or BatchStatus.MAKER_DRAFT))
            throw new InvalidOperationException($"Batch #{batch.BatchNo} is in '{batch.BatchStatus}' state and cannot be signed.");

        var signedUtc = DateTime.UtcNow;
        var oldBatchStatus = batch.BatchStatus.ToString();

        batch.CheckerUserId = actor.ActorId;
        batch.CheckerName = actor.FullName;
        batch.CheckerSignedOn = signedUtc;
        batch.ESignHash = _workflowService.GenerateMakerCheckerESignHash(thread.ThreadId, batch.BatchNo, actor.FullName, signedUtc);
        batch.BatchStatus = BatchStatus.SUBMITTED_TO_PFC;

        if (!string.IsNullOrWhiteSpace(request.CheckerRemarks))
        {
            batch.ResponseRemarks = $"{batch.ResponseRemarks}\n[Checker Sign-Off Note]: {request.CheckerRemarks.Trim()}";
        }

        thread.ThreadStatus = ThreadStatus.BORROWER_SUBMITTED;
        await _queryRepo.UpdateAsync(thread, cancellationToken).ConfigureAwait(false);

        var propRef = proposal.ProposalNo ?? $"APP-#{proposal.ProposalId:D4}";
        await _auditAndEmail.LogAuditAsync(
            proposal.ProposalId,
            "SUBMISSION_BATCH",
            "CHECKER_ESIGN_SUBMITTED",
            oldBatchStatus,
            $"SUBMITTED_TO_PFC | Thread #{thread.ThreadId} Batch #{batch.BatchNo} | {batch.ESignHash}",
            actor,
            ipAddress,
            cancellationToken).ConfigureAwait(false);

        var pfcOfficerEmails = await GetAssignedPfcOfficerEmailsAsync(proposal, cancellationToken).ConfigureAwait(false);
        await _auditAndEmail.QueueSimulatedEmailAsync(
            proposal.ProposalId,
            propRef,
            pfcOfficerEmails,
            $"{actor.Email}, hou.projects@pfcindia.com",
            $"[PIEP Submission] Digitally Signed Batch #{batch.BatchNo} Submitted for Query #{thread.ThreadId} - {propRef}",
            $"<p><strong>{actor.FullName} (Borrower Auth Signatory / Checker)</strong> has digitally signed and submitted Response Batch #{batch.BatchNo} for <strong>Query #{thread.ThreadId}: {thread.SubjectLine}</strong>.</p>" +
            $"<p><strong>e-Sign Hash:</strong> <code>{batch.ESignHash}</code><br/><strong>Signed On:</strong> {signedUtc.ToLocalTime():dd MMM yyyy hh:mm tt}</p>" +
            $"<p>Please review in PIEP and mark as <strong>Accept &amp; Log</strong> or <strong>Return for Clarification</strong>.</p>",
            "CHECKER_ESIGN_SUBMITTED",
            cancellationToken).ConfigureAwait(false);

        return (thread, batch);
    }

    public async Task<(InfoRequestThread Thread, SubmissionBatch Batch)> OfficerReviewBatchAsync(
        OfficerReviewBatchRequest request,
        DemoUserContext actor,
        string ipAddress,
        CancellationToken cancellationToken = default)
    {
        if (!actor.IsPfcInternal)
            throw new UnauthorizedAccessException("Only PFC internal officers can review submitted borrower batches.");

        var proposal = await _proposalRepo.GetByIdAsync(request.ProposalId, cancellationToken).ConfigureAwait(false)
            ?? throw new KeyNotFoundException($"Proposal #{request.ProposalId} not found.");

        var thread = await _queryRepo.GetByIdAsync(request.ThreadId, cancellationToken).ConfigureAwait(false)
            ?? throw new KeyNotFoundException($"Query thread #{request.ThreadId} not found.");

        var batch = thread.Batches.FirstOrDefault(b => b.BatchId == request.BatchId)
            ?? throw new KeyNotFoundException($"Batch #{request.BatchId} not found.");

        if (batch.BatchStatus != BatchStatus.SUBMITTED_TO_PFC)
            throw new InvalidOperationException("Only batches formally signed & submitted to PFC can be reviewed.");

        var oldStatus = thread.ThreadStatus.ToString();
        batch.OfficerRemarks = request.OfficerRemarks.Trim();
        batch.ReviewedByOfficer = actor.ActorId;
        batch.ReviewedByOfficerName = actor.FullName;
        batch.ReviewedOn = DateTime.UtcNow;

        string actionName;
        if (request.AcceptAndLog)
        {
            batch.BatchStatus = BatchStatus.ACCEPTED;
            thread.ThreadStatus = ThreadStatus.ACCEPTED_LOGGED;
            thread.ClosedOn = DateTime.UtcNow;
            actionName = "QUERY_ACCEPTED_LOGGED";
        }
        else
        {
            batch.BatchStatus = BatchStatus.CLARIFY_RETURNED;
            thread.ThreadStatus = ThreadStatus.CLARIFY;
            actionName = "QUERY_CLARIFY_RETURNED";
        }

        await _queryRepo.UpdateAsync(thread, cancellationToken).ConfigureAwait(false);

        var propRef = proposal.ProposalNo ?? $"APP-#{proposal.ProposalId:D4}";
        await _auditAndEmail.LogAuditAsync(
            proposal.ProposalId,
            "SUBMISSION_BATCH",
            actionName,
            oldStatus,
            $"{thread.ThreadStatus} | Thread #{thread.ThreadId} Batch #{batch.BatchNo} | Remarks: {batch.OfficerRemarks}",
            actor,
            ipAddress,
            cancellationToken).ConfigureAwait(false);

        var borrowerEmails = await GetBorrowerContactEmailsAsync(proposal.CompanyId, cancellationToken).ConfigureAwait(false);
        var subject = request.AcceptAndLog
            ? $"[PIEP Query #{thread.ThreadId} Accepted & Logged] Batch #{batch.BatchNo} Approved - {propRef}"
            : $"[PIEP Clarification Required] Batch #{batch.BatchNo} Returned on Query #{thread.ThreadId} - {propRef}";

        var body = request.AcceptAndLog
            ? $"<p><strong>{actor.FullName}</strong> has reviewed and <strong>ACCEPTED &amp; LOGGED</strong> Batch #{batch.BatchNo} for <strong>Query #{thread.ThreadId}: {thread.SubjectLine}</strong>.</p><p><strong>Officer Remarks:</strong> {batch.OfficerRemarks}</p>"
            : $"<p><strong>{actor.FullName}</strong> has returned Batch #{batch.BatchNo} for <strong>Clarification</strong> on <strong>Query #{thread.ThreadId}: {thread.SubjectLine}</strong>.</p><p><strong>Officer Remarks:</strong> {batch.OfficerRemarks}</p><p><em>Borrower Maker may now draft Batch #{batch.BatchNo + 1} for Checker e-Sign resubmission.</em></p>";

        await _auditAndEmail.QueueSimulatedEmailAsync(
            proposal.ProposalId,
            propRef,
            borrowerEmails,
            $"{actor.Email}, hou.projects@pfcindia.com",
            subject,
            body,
            actionName,
            cancellationToken).ConfigureAwait(false);

        return (thread, batch);
    }

    private async Task<string> GetBorrowerContactEmailsAsync(int companyId, CancellationToken cancellationToken)
    {
        var company = await _borrowerRepo.GetCompanyByIdAsync(companyId, cancellationToken).ConfigureAwait(false);
        if (company is null || company.Delegates.Count == 0)
            return "borrower.desk@company.in";

        var emails = company.Delegates.Where(d => d.IsActive).Select(d => d.EmailId).Distinct().ToList();
        return emails.Count > 0 ? string.Join(", ", emails) : "borrower.desk@company.in";
    }

    private async Task<string> GetBorrowerCheckerEmailAsync(int companyId, CancellationToken cancellationToken)
    {
        var company = await _borrowerRepo.GetCompanyByIdAsync(companyId, cancellationToken).ConfigureAwait(false);
        var checker = company?.Delegates.FirstOrDefault(d => d.IsActive && d.RoleType == BorrowerRoleType.CHECKER_AUTH);
        return checker?.EmailId ?? "cfo@company.in";
    }

    private async Task<string> GetAssignedPfcOfficerEmailsAsync(LoanProposal proposal, CancellationToken cancellationToken)
    {
        var officers = await _borrowerRepo.GetAllOfficersAsync(cancellationToken).ConfigureAwait(false);
        var assignedIds = proposal.OfficerAssignments.Where(a => a.IsCurrentOwner).Select(a => a.OfficerId).ToHashSet();
        var emails = officers.Where(o => assignedIds.Contains(o.OfficerId)).Select(o => o.EmailId).Distinct().ToList();
        return emails.Count > 0 ? string.Join(", ", emails) : "proj.officer@pfcindia.com, ea.appraisal@pfcindia.com";
    }
}
