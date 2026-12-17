using System.Security.Cryptography;
using System.Text;
using PIEP.BLL.Interfaces;
using PIEP.DAL.Interfaces;
using PIEP.Models.Entities;
using PIEP.Models.Enums;
using PIEP.Models.ViewModels;

namespace PIEP.BLL.Services;

public class WorkflowService : IWorkflowService
{
    private readonly IProposalRepository _proposalRepo;
    private readonly IBorrowerRepository _borrowerRepo;
    private readonly IDocumentRepository _documentRepo;
    private readonly IAuditAndEmailService _auditAndEmail;

    public WorkflowService(
        IProposalRepository proposalRepo,
        IBorrowerRepository borrowerRepo,
        IDocumentRepository documentRepo,
        IAuditAndEmailService auditAndEmail)
    {
        _proposalRepo = proposalRepo;
        _borrowerRepo = borrowerRepo;
        _documentRepo = documentRepo;
        _auditAndEmail = auditAndEmail;
    }

    public (ProposalStage InitialStage, bool IsOnlineFasc, OfficerUnit TargetEdUnit) DetermineTechAutoRouting(TechnologyType techType)
    {
        var isOnlineFasc = techType == TechnologyType.SOLAR_WIND;
        var targetEdUnit = techType == TechnologyType.NEW_TECH_BDU ? OfficerUnit.BDU : OfficerUnit.PROJECT;
        return (ProposalStage.ED_ROUTED, isOnlineFasc, targetEdUnit);
    }

    public async Task<(LoanProposal Proposal, string Status)> CreateLoanProposalAsync(
        CreateLoanProposalViewModel request,
        DemoUserContext actor,
        string ipAddress,
        CancellationToken cancellationToken = default)
    {
        var company = await _borrowerRepo.GetCompanyByIdAsync(request.CompanyId, cancellationToken).ConfigureAwait(false)
            ?? throw new KeyNotFoundException($"Borrower company #{request.CompanyId} not found.");

        var (initialStage, isOnlineFasc, targetEdUnit) = DetermineTechAutoRouting(request.TechnologyType);

        // Normalize Amount Sought Details rows (Product Master breakdown)
        var cleanedProducts = (request.AmountSoughtDetails ?? new List<AmountSoughtItem>())
            .Where(item => !string.IsNullOrWhiteSpace(item.ProductName) || item.AmountSoughtInCurrency > 0)
            .Select(item =>
            {
                var rate = item.ExchangeRate > 0 ? item.ExchangeRate : 1.00m;
                var computedInr = item.AmountInrCr > 0
                    ? item.AmountInrCr
                    : Math.Round(item.AmountSoughtInCurrency * rate, 2);
                return new AmountSoughtItem
                {
                    ProductCode = (item.ProductCode ?? string.Empty).Trim(),
                    ProductName = (item.ProductName ?? string.Empty).Trim(),
                    EntryType = string.IsNullOrWhiteSpace(item.EntryType) ? "Fresh" : item.EntryType.Trim(),
                    Currency = string.IsNullOrWhiteSpace(item.Currency) ? "INR" : item.Currency.Trim().ToUpperInvariant(),
                    AmountSoughtInCurrency = item.AmountSoughtInCurrency,
                    ExchangeRate = rate,
                    AmountInrCr = computedInr
                };
            })
            .ToList();

        var totalSoughtCr = cleanedProducts.Count > 0 && cleanedProducts.Sum(x => x.AmountInrCr) > 0
            ? cleanedProducts.Sum(x => x.AmountInrCr)
            : request.AmountSoughtCr;

        var maxPermissibleAmt = request.MaxPermissibleAmountCr > 0
            ? request.MaxPermissibleAmountCr
            : Math.Round(request.ProposalCostCr * request.MaxPermissibleLoanPct / 100m, 2);

        var effectiveSector = string.IsNullOrWhiteSpace(request.SectorOverride) ? company.Sector : request.SectorOverride.Trim().ToUpperInvariant();
        var effectiveState = string.IsNullOrWhiteSpace(request.StateOverride) ? company.StateName : request.StateOverride.Trim();

        var proposal = new LoanProposal
        {
            CompanyId = company.CompanyId,
            CompanyName = company.CompanyName,
            Sector = effectiveSector,
            StateName = effectiveState,
            ProjectName = request.ProjectName.Trim(),
            TechnologyType = request.TechnologyType,
            SchemeType = request.SchemeType.Trim(),
            SubSchemeType = string.IsNullOrWhiteSpace(request.SubSchemeType) ? request.SchemeCategory.Trim() : request.SubSchemeType.Trim(),
            ProposalCostCr = request.ProposalCostCr,
            AmountSoughtCr = totalSoughtCr,
            IsOnlineFasc = isOnlineFasc,
            CurrentStage = initialStage,
            IpfsSyncStatus = "PENDING",
            ReceiptDate = request.ReceiptDate == default ? DateTime.UtcNow : request.ReceiptDate.ToUniversalTime(),
            SubmittedByUserId = actor.ActorId,
            SubmittedByName = actor.FullName,

            // Standard PFC PAMS Proposal Details fields
            ProposalDate = request.ProposalDate == default ? DateTime.UtcNow : request.ProposalDate.ToUniversalTime(),
            MainType = (request.MainType ?? string.Empty).Trim(),
            SubType = (request.SubType ?? string.Empty).Trim(),
            SubSubType = (request.SubSubType ?? string.Empty).Trim(),
            MaxPermissibleLoanPct = request.MaxPermissibleLoanPct,
            MaxPermissibleAmountCr = maxPermissibleAmt,
            SchemeCategory = (request.SchemeCategory ?? string.Empty).Trim(),
            ProjectFinancing = request.ProjectFinancing,
            SiteVisitRequired = request.SiteVisitRequired,
            CapacityMw = request.CapacityMw,
            MapProject = request.MapProject?.Trim(),
            LoanType = string.IsNullOrWhiteSpace(request.LoanType) ? "Normal" : request.LoanType.Trim(),
            Location = request.Location?.Trim(),
            SanctionDepartment = request.SanctionDepartment?.Trim(),
            DisbursementDepartment = request.DisbursementDepartment?.Trim(),
            ErpSchemeCode = request.ErpSchemeCode?.Trim(),
            LetterNo = request.LetterNo?.Trim(),
            CompleteInfoReceiptDate = request.CompleteInfoReceiptDate?.ToUniversalTime(),
            ProposalNature = string.IsNullOrWhiteSpace(request.ProposalNature) ? "New" : request.ProposalNature.Trim(),
            ExistingMasterLoanNo = request.ExistingMasterLoanNo?.Trim(),
            OrganizationId = string.IsNullOrWhiteSpace(request.OrganizationId) ? "PFC" : request.OrganizationId.Trim(),
            IssueToAppraisalOfficerDate = request.IssueToAppraisalOfficerDate?.ToUniversalTime(),
            ReceiptByHouDate = request.ReceiptByHouDate?.ToUniversalTime(),
            Remarks = request.Remarks?.Trim(),
            AmountSoughtDetails = cleanedProducts,

            FinancialSummary = new LoanFinancialSummary
            {
                ProjectCostCr = request.ProposalCostCr,
                DebtEquityRatio = request.ProposalCostCr > 0
                    ? $"{Math.Round((totalSoughtCr / request.ProposalCostCr) * 100)}:{Math.Max(0, 100 - Math.Round((totalSoughtCr / request.ProposalCostCr) * 100))}"
                    : "70:30",
                RepaymentStatus = "Pre-Sanction / Under Initial Screening",
                SecurityStatus = "To be finalized during Appraisal",
                KeyHighlightNotes = $"Auto-routed under {request.TechnologyType} norms to ED ({targetEdUnit}). Online FASC: {(isOnlineFasc ? "Yes" : "No")}. Loan Type: {request.LoanType} | Nature: {request.ProposalNature}.",
                LastUpdatedOn = DateTime.UtcNow
            },
            UnitReviews = new List<ProposalUnitReview>
            {
                new()
                {
                    ReviewId = 1, UnitType = ReviewUnitType.EA_UNIT,
                    ReviewStatus = ReviewStatus.PENDING, ReviewedByName = "Awaiting EA Unit",
                    Remarks = "Queued for Entity Appraisal review."
                },
                new()
                {
                    ReviewId = 2, UnitType = ReviewUnitType.PROJECT_UNIT,
                    ReviewStatus = ReviewStatus.PENDING, ReviewedByName = "Awaiting Project Unit",
                    Remarks = "Queued for Project Technical review."
                }
            }
        };

        // Auto-assign respective active ED per SP_CREATE_LOAN_PROPOSAL
        var officers = await _borrowerRepo.GetAllOfficersAsync(cancellationToken).ConfigureAwait(false);
        var edOfficer = officers.FirstOrDefault(o =>
            o.UnitName == targetEdUnit &&
            o.DesignationRole == OfficerDesignationRole.ED &&
            o.IsActive);

        if (edOfficer is not null)
        {
            proposal.OfficerAssignments.Add(new OfficerAssignment
            {
                AssignmentId = 1,
                OfficerId = edOfficer.OfficerId,
                OfficerName = edOfficer.FullName,
                AssignedRole = AssignedOfficerRole.ED,
                IsCurrentOwner = true,
                AssignedBy = null,
                AssignedByName = "AUTO_ROUTER",
                AssignedOn = DateTime.UtcNow,
                HandoverRemarks = $"Auto-routed via SP_CREATE_LOAN_PROPOSAL ({request.TechnologyType} -> {targetEdUnit})"
            });
        }

        var created = await _proposalRepo.AddAsync(proposal, cancellationToken).ConfigureAwait(false);

        if (created.FinancialSummary is not null)
        {
            created.FinancialSummary.ProposalId = created.ProposalId;
            created.FinancialSummary.SummaryId = created.ProposalId;
        }
        foreach (var a in created.OfficerAssignments) a.ProposalId = created.ProposalId;
        foreach (var r in created.UnitReviews) r.ProposalId = created.ProposalId;

        await _proposalRepo.UpdateAsync(created, cancellationToken).ConfigureAwait(false);

        await _auditAndEmail.LogAuditAsync(
            created.ProposalId,
            "LOAN_PROPOSAL",
            "CREATED",
            null,
            $"ED_ROUTED | Tech={request.TechnologyType} | OnlineFASC={(isOnlineFasc ? "Y" : "N")} | Org={created.OrganizationId} | ERP={created.ErpSchemeCode} | RoutedTo={edOfficer?.FullName ?? targetEdUnit.ToString()}",
            actor,
            ipAddress,
            cancellationToken).ConfigureAwait(false);

        var edEmail = edOfficer?.EmailId ?? (targetEdUnit == OfficerUnit.BDU ? "ed.bdu@pfcindia.com" : "ed.projects@pfcindia.com");
        var borrowerEmails = GetCompanyEmails(company, actor.Email);

        await _auditAndEmail.QueueSimulatedEmailAsync(
            created.ProposalId,
            $"APP-#{created.ProposalId:D4} (Pending Dual-Approval)",
            edEmail,
            $"{borrowerEmails}, hou.projects@pfcindia.com",
            $"[PIEP] New {request.TechnologyType} Proposal Routed to ED ({targetEdUnit}) - {created.ProjectName}",
            $"<p>A new loan application seeking <strong>&#8377;{totalSoughtCr:N2} Cr.</strong> (Project Cost: &#8377;{request.ProposalCostCr:N2} Cr., Max Permissible: {request.MaxPermissibleLoanPct:N0}%) has been submitted by <strong>{company.CompanyName}</strong>.</p>" +
            $"<p><strong>Auto-Routing Applied:</strong> <code>{request.TechnologyType}</code> &rarr; <strong>{edOfficer?.FullName ?? $"ED ({targetEdUnit})"}</strong> | <strong>Online FASC Flag:</strong> <code>{(isOnlineFasc ? "Y" : "N")}</code> | <strong>ERP Code:</strong> <code>{created.ErpSchemeCode}</code>.</p>",
            "SP_CREATE_LOAN_PROPOSAL",
            cancellationToken).ConfigureAwait(false);

        return (created, "SUCCESS");
    }

    public async Task<List<ProjectDocument>> RegisterProposalDocumentsAsync(
        int proposalId,
        List<UploadedFilePayload> uploadedFiles,
        DemoUserContext actor,
        string ipAddress,
        CancellationToken cancellationToken = default)
    {
        var savedDocs = new List<ProjectDocument>();
        if (uploadedFiles.Count == 0) return savedDocs;

        var uploaderRole = actor.IsPfcInternal
            ? actor.Role switch
            {
                DemoRole.EA_Officer => DocumentUploaderRole.EA_UNIT,
                DemoRole.Legal_Officer => DocumentUploaderRole.LEGAL_UNIT,
                _ => DocumentUploaderRole.PROJECT_UNIT
            }
            : DocumentUploaderRole.BORROWER;

        foreach (var file in uploadedFiles)
        {
            var doc = await _documentRepo.AddAsync(new ProjectDocument
            {
                ProposalId = proposalId,
                DocCategory = file.DocCategory,
                PeriodOrRef = file.PeriodOrRef ?? "Initial Application",
                Remarks = file.Remarks ?? $"Uploaded with {file.DocCategory}",
                OriginalFileName = file.OriginalFileName,
                StorageRelPath = file.StorageRelPath,
                FileSizeBytes = file.FileSizeBytes,
                Sha256Checksum = file.Sha256Checksum,
                UploadedByRole = uploaderRole,
                UploadedById = actor.ActorId,
                UploadedByName = actor.FullName,
                UploadedOn = DateTime.UtcNow
            }, cancellationToken).ConfigureAwait(false);

            savedDocs.Add(doc);
        }

        await _auditAndEmail.LogAuditAsync(
            proposalId,
            "PROJECT_DOCUMENTS",
            "INITIAL_DOCS_UPLOADED",
            null,
            $"{savedDocs.Count} file(s): {string.Join(", ", savedDocs.Select(d => $"{d.DocCategory}:{d.OriginalFileName}"))}",
            actor,
            ipAddress,
            cancellationToken).ConfigureAwait(false);

        return savedDocs;
    }

    public async Task<(LoanProposal Proposal, OfficerAssignment Assignment)> AssignOfficerAsync(
        AssignOfficerRequest request,
        DemoUserContext actor,
        string ipAddress,
        CancellationToken cancellationToken = default)
    {
        if (!actor.IsPfcInternal)
            throw new UnauthorizedAccessException("Only PFC internal officers (ED / HOU) can mark or assign officers.");

        var proposal = await _proposalRepo.GetByIdAsync(request.ProposalId, cancellationToken).ConfigureAwait(false)
            ?? throw new KeyNotFoundException($"Proposal #{request.ProposalId} not found.");

        var officers = await _borrowerRepo.GetAllOfficersAsync(cancellationToken).ConfigureAwait(false);
        var officer = officers.FirstOrDefault(o => o.OfficerId == request.OfficerId && o.IsActive)
            ?? throw new KeyNotFoundException($"Officer #{request.OfficerId} not found or inactive.");

        var remarks = string.IsNullOrWhiteSpace(request.HandoverRemarks)
            ? $"Marked as {request.AssignedRole} by {actor.FullName}"
            : request.HandoverRemarks.Trim();

        // Retire previous active owner for the same role (mirrors SP_TRANSFER_OFFICER_RIGHTS)
        var previous = proposal.OfficerAssignments.FirstOrDefault(a =>
            a.AssignedRole == request.AssignedRole && a.IsCurrentOwner);

        var oldVal = previous is not null ? $"{previous.OfficerName} (#{previous.OfficerId})" : "UNASSIGNED";

        if (previous is not null && previous.OfficerId == officer.OfficerId)
        {
            return (proposal, previous);
        }

        if (previous is not null)
        {
            previous.IsCurrentOwner = false;
            previous.TransferredOn = DateTime.UtcNow;
            previous.HandoverRemarks = remarks;
        }

        var nextId = proposal.OfficerAssignments.Count == 0
            ? 1
            : proposal.OfficerAssignments.Max(a => a.AssignmentId) + 1;

        var newAssignment = new OfficerAssignment
        {
            AssignmentId = nextId,
            ProposalId = proposal.ProposalId,
            OfficerId = officer.OfficerId,
            OfficerName = officer.FullName,
            AssignedRole = request.AssignedRole,
            IsCurrentOwner = true,
            AssignedBy = actor.ActorId,
            AssignedByName = actor.FullName,
            AssignedOn = DateTime.UtcNow,
            HandoverRemarks = remarks
        };

        proposal.OfficerAssignments.Add(newAssignment);

        // If ED marks HOU while proposal is ED_ROUTED, advance to HOU_REVIEW
        if (request.AssignedRole == AssignedOfficerRole.HOU && proposal.CurrentStage == ProposalStage.ED_ROUTED)
        {
            proposal.CurrentStage = ProposalStage.HOU_REVIEW;
        }

        await _proposalRepo.UpdateAsync(proposal, cancellationToken).ConfigureAwait(false);

        var propRef = proposal.ProposalNo ?? $"APP-#{proposal.ProposalId:D4}";
        await _auditAndEmail.LogAuditAsync(
            proposal.ProposalId,
            "OFFICER_ASSIGNMENT",
            $"MARKED_{request.AssignedRole}",
            oldVal,
            $"{officer.FullName} (#{officer.OfficerId}) | Stage={proposal.CurrentStage}",
            actor,
            ipAddress,
            cancellationToken).ConfigureAwait(false);

        await _auditAndEmail.QueueSimulatedEmailAsync(
            proposal.ProposalId,
            propRef,
            officer.EmailId,
            $"{actor.Email}, hou.projects@pfcindia.com",
            $"[PIEP Marking] You have been marked as {request.AssignedRole} - {propRef}",
            $"<p><strong>{actor.FullName} ({actor.RoleLabel})</strong> has marked <strong>{officer.FullName}</strong> as <strong>{request.AssignedRole}</strong> for <strong>{proposal.ProjectName}</strong> ({propRef}).</p>" +
            $"<p><strong>Remarks:</strong> {remarks}</p>",
            "OFFICER_MARKING",
            cancellationToken).ConfigureAwait(false);

        return (proposal, newAssignment);
    }

    public async Task<(LoanProposal Proposal, string? ProposalNo, string Message)> SubmitUnitReviewAsync(
        int proposalId,
        ReviewUnitType unitType,
        ReviewStatus status,
        string remarks,
        DemoUserContext actor,
        string ipAddress,
        CancellationToken cancellationToken = default)
    {
        if (!actor.IsPfcInternal)
            throw new UnauthorizedAccessException("Only PFC Officers can submit Dual-Unit Approval reviews. Switch Demo Role to EA_Officer, Project_Officer, HOU, or ED.");

        if (unitType == ReviewUnitType.EA_UNIT && actor.Role == DemoRole.Project_Officer)
            throw new UnauthorizedAccessException("Segregation of Duties: Project_Officer cannot submit the EA_UNIT review. Switch Demo Role to EA_Officer (or HOU/ED).");

        if (unitType == ReviewUnitType.PROJECT_UNIT && actor.Role == DemoRole.EA_Officer)
            throw new UnauthorizedAccessException("Segregation of Duties: EA_Officer cannot submit the PROJECT_UNIT review. Switch Demo Role to Project_Officer (or HOU/ED).");

        var proposal = await _proposalRepo.GetByIdAsync(proposalId, cancellationToken).ConfigureAwait(false)
            ?? throw new KeyNotFoundException($"Proposal #{proposalId} not found.");

        var company = await _borrowerRepo.GetCompanyByIdAsync(proposal.CompanyId, cancellationToken).ConfigureAwait(false);
        var officers = await _borrowerRepo.GetAllOfficersAsync(cancellationToken).ConfigureAwait(false);

        var borrowerEmails = GetCompanyEmails(company, "borrower.desk@company.in");
        var houEdCc = GetHouAndEdEmails(proposal, officers);

        // Upsert Unit Review (mirrors MERGE INTO PIEP_PROPOSAL_UNIT_REVIEWS)
        var existing = proposal.UnitReviews.FirstOrDefault(r => r.UnitType == unitType);
        var oldStatus = existing?.ReviewStatus.ToString() ?? "NONE";

        if (existing is null)
        {
            proposal.UnitReviews.Add(new ProposalUnitReview
            {
                ReviewId = proposal.UnitReviews.Count == 0 ? 1 : proposal.UnitReviews.Max(r => r.ReviewId) + 1,
                ProposalId = proposalId,
                UnitType = unitType,
                ReviewedByOfficer = actor.ActorId,
                ReviewedByName = actor.FullName,
                ReviewStatus = status,
                Remarks = remarks.Trim(),
                ActionDate = DateTime.UtcNow
            });
        }
        else
        {
            existing.ReviewedByOfficer = actor.ActorId;
            existing.ReviewedByName = actor.FullName;
            existing.ReviewStatus = status;
            existing.Remarks = remarks.Trim();
            existing.ActionDate = DateTime.UtcNow;
        }

        string message;
        if (status is ReviewStatus.REJECTED or ReviewStatus.REVISE)
        {
            proposal.CurrentStage = status == ReviewStatus.REJECTED
                ? ProposalStage.REJECTED
                : ProposalStage.REVISION_REQ;
            message = $"Proposal marked as {status} by {unitType}. CurrentStage updated to {proposal.CurrentStage}.";

            await _auditAndEmail.QueueSimulatedEmailAsync(
                proposal.ProposalId,
                proposal.ProposalNo ?? $"APP-#{proposal.ProposalId:D4}",
                borrowerEmails,
                houEdCc,
                $"[PIEP Dual-Unit Gate] Proposal Marked {status} by {unitType} - {proposal.ProjectName}",
                $"<p><strong>{unitType} ({actor.FullName})</strong> has marked your proposal <strong>{proposal.ProjectName}</strong> as <strong>{status}</strong>.</p>" +
                $"<p><strong>Remarks:</strong> {remarks.Trim()}</p>",
                $"UNIT_REVIEW_{status}",
                cancellationToken).ConfigureAwait(false);
        }
        else
        {
            // Check if BOTH EA_UNIT and PROJECT_UNIT have ACCEPTED (exact SP_SUBMIT_UNIT_REVIEW logic)
            var eaAccepted = proposal.UnitReviews.Any(r => r.UnitType == ReviewUnitType.EA_UNIT && r.ReviewStatus == ReviewStatus.ACCEPTED);
            var projAccepted = proposal.UnitReviews.Any(r => r.UnitType == ReviewUnitType.PROJECT_UNIT && r.ReviewStatus == ReviewStatus.ACCEPTED);

            if (eaAccepted && projAccepted && string.IsNullOrWhiteSpace(proposal.ProposalNo))
            {
                proposal.ProposalNo = await _proposalRepo.GenerateNextProposalNoAsync(cancellationToken).ConfigureAwait(false);
                proposal.CurrentStage = ProposalStage.REGISTERED;
                message = $"Dual-unit approval complete. Generated Proposal No: {proposal.ProposalNo} (Stage: REGISTERED).";

                // Registration email strictly To: Borrower, CC: HOU & ED
                await _auditAndEmail.QueueSimulatedEmailAsync(
                    proposal.ProposalId,
                    proposal.ProposalNo,
                    borrowerEmails,
                    houEdCc,
                    $"[PIEP Registered] Unique Proposal No. {proposal.ProposalNo} Generated - {proposal.ProjectName}",
                    $"<p>Dear Borrower,</p>" +
                    $"<p>Both <strong>EA Unit</strong> and <strong>Project Unit</strong> have formally <strong>ACCEPTED</strong> your loan application for <strong>{proposal.ProjectName}</strong>.</p>" +
                    $"<p><strong>Assigned Proposal No.:</strong> <code>{proposal.ProposalNo}</code><br/>" +
                    $"<strong>Current Stage:</strong> <code>REGISTERED</code><br/>" +
                    $"<strong>Online FASC Route:</strong> {(proposal.IsOnlineFasc ? "Enabled (Solar/Wind)" : "Standard Appraisal")}</p>",
                    "DUAL_UNIT_REGISTRATION",
                    cancellationToken).ConfigureAwait(false);
            }
            else if (eaAccepted && projAccepted && !string.IsNullOrWhiteSpace(proposal.ProposalNo))
            {
                message = $"{unitType} review updated to ACCEPTED. Existing Proposal No: {proposal.ProposalNo}.";
            }
            else
            {
                var pendingUnit = eaAccepted ? "PROJECT_UNIT" : "EA_UNIT";
                message = $"{unitType} accepted. Awaiting {pendingUnit} concurrence to generate Proposal No.";

                await _auditAndEmail.QueueSimulatedEmailAsync(
                    proposal.ProposalId,
                    proposal.ProposalNo ?? $"APP-#{proposal.ProposalId:D4} (Pending Dual-Approval)",
                    pendingUnit == "PROJECT_UNIT" ? "proj.officer@pfcindia.com" : "ea.appraisal@pfcindia.com",
                    houEdCc,
                    $"[PIEP Dual-Unit Gate] {unitType} Accepted - Awaiting {pendingUnit} Sign-off",
                    $"<p><strong>{unitType} ({actor.FullName})</strong> has recorded <strong>ACCEPTED</strong> for <strong>{proposal.ProjectName}</strong>.</p>" +
                    $"<p><strong>Remarks:</strong> {remarks.Trim()}</p>" +
                    $"<p>Unique Proposal Number (<code>P/XXXXXX</code>) will auto-generate once <strong>{pendingUnit}</strong> also marks ACCEPTED.</p>",
                    "SP_SUBMIT_UNIT_REVIEW",
                    cancellationToken).ConfigureAwait(false);
            }
        }

        await _proposalRepo.UpdateAsync(proposal, cancellationToken).ConfigureAwait(false);

        await _auditAndEmail.LogAuditAsync(
            proposal.ProposalId,
            "UNIT_REVIEW",
            $"{unitType}_{status}",
            oldStatus,
            $"Status={status} | Stage={proposal.CurrentStage} | ProposalNo={proposal.ProposalNo ?? "PENDING"}",
            actor,
            ipAddress,
            cancellationToken).ConfigureAwait(false);

        return (proposal, proposal.ProposalNo, message);
    }

    public async Task<LoanProposal> AdvanceProposalStageAsync(
        AdvanceStageRequest request,
        DemoUserContext actor,
        string ipAddress,
        CancellationToken cancellationToken = default)
    {
        if (!actor.IsPfcInternal)
            throw new UnauthorizedAccessException("Only PFC internal officers can advance proposal workflow stages.");

        var proposal = await _proposalRepo.GetByIdAsync(request.ProposalId, cancellationToken).ConfigureAwait(false)
            ?? throw new KeyNotFoundException($"Proposal #{request.ProposalId} not found.");

        var oldStage = proposal.CurrentStage;
        proposal.CurrentStage = request.TargetStage;

        if (request.TargetStage is ProposalStage.SANCTIONED or ProposalStage.ACTIVE_MONITORING && string.IsNullOrWhiteSpace(proposal.LoanNo))
        {
            proposal.LoanNo = $"PFC/LN/{DateTime.UtcNow.Year}/{proposal.ProposalId:D5}";
            if (proposal.FinancialSummary is not null && proposal.FinancialSummary.SanctionedLoanCr == 0)
            {
                proposal.FinancialSummary.SanctionedLoanCr = proposal.AmountSoughtCr;
                proposal.FinancialSummary.LastUpdatedOn = DateTime.UtcNow;
            }
        }

        await _proposalRepo.UpdateAsync(proposal, cancellationToken).ConfigureAwait(false);

        var propRef = proposal.ProposalNo ?? $"APP-#{proposal.ProposalId:D4}";
        await _auditAndEmail.LogAuditAsync(
            proposal.ProposalId,
            "LOAN_PROPOSAL",
            "STAGE_CHANGED",
            oldStage.ToString(),
            $"{request.TargetStage} {(string.IsNullOrWhiteSpace(request.Remarks) ? "" : $"| {request.Remarks.Trim()}")}",
            actor,
            ipAddress,
            cancellationToken).ConfigureAwait(false);

        var company = await _borrowerRepo.GetCompanyByIdAsync(proposal.CompanyId, cancellationToken).ConfigureAwait(false);
        var officers = await _borrowerRepo.GetAllOfficersAsync(cancellationToken).ConfigureAwait(false);

        await _auditAndEmail.QueueSimulatedEmailAsync(
            proposal.ProposalId,
            propRef,
            GetCompanyEmails(company, "borrower.desk@company.in"),
            GetHouAndEdEmails(proposal, officers),
            $"[PIEP Stage Update] {propRef} moved to {request.TargetStage}",
            $"<p><strong>{actor.FullName} ({actor.RoleLabel})</strong> updated <strong>{proposal.ProjectName}</strong> ({propRef}) from <code>{oldStage}</code> to <code>{request.TargetStage}</code>.</p>" +
            (string.IsNullOrWhiteSpace(request.Remarks) ? "" : $"<p><strong>Remarks:</strong> {request.Remarks.Trim()}</p>"),
            "STAGE_TRANSITION",
            cancellationToken).ConfigureAwait(false);

        return proposal;
    }

    public async Task<(bool Success, string Status)> TransferOfficerRightsAsync(
        int proposalId,
        int oldOfficerId,
        int newOfficerId,
        AssignedOfficerRole assignedRole,
        string remarks,
        DemoUserContext actor,
        string ipAddress,
        CancellationToken cancellationToken = default)
    {
        if (actor.Role is not (DemoRole.HOU or DemoRole.ED_Projects or DemoRole.ED_BDU))
            throw new UnauthorizedAccessException("RBAC Rule: Only HOU or ED (Projects/BDU) can execute Officer Handover & Rights Transfer. Switch Demo Role to HOU, ED_Projects, or ED_BDU.");

        if (oldOfficerId == newOfficerId)
            throw new InvalidOperationException("Outgoing and incoming officers cannot be the same person.");

        if (string.IsNullOrWhiteSpace(remarks))
            throw new InvalidOperationException("HandoverRemarks are mandatory for audit compliance.");

        var proposal = await _proposalRepo.GetByIdAsync(proposalId, cancellationToken).ConfigureAwait(false)
            ?? throw new KeyNotFoundException($"Proposal #{proposalId} not found.");

        var officers = await _borrowerRepo.GetAllOfficersAsync(cancellationToken).ConfigureAwait(false);
        var oldOfficer = officers.FirstOrDefault(o => o.OfficerId == oldOfficerId);
        var newOfficer = officers.FirstOrDefault(o => o.OfficerId == newOfficerId && o.IsActive)
            ?? throw new KeyNotFoundException($"Target officer #{newOfficerId} not found or inactive.");

        var trimmedRemarks = remarks.Trim();

        // Exact SP_TRANSFER_OFFICER_RIGHTS logic: retire outgoing officer assignment preserving history
        var currentAssignment = proposal.OfficerAssignments.FirstOrDefault(a =>
            a.OfficerId == oldOfficerId &&
            a.AssignedRole == assignedRole &&
            a.IsCurrentOwner)
            ?? proposal.OfficerAssignments.FirstOrDefault(a =>
                a.AssignedRole == assignedRole &&
                a.IsCurrentOwner);

        if (currentAssignment is not null)
        {
            currentAssignment.IsCurrentOwner = false;
            currentAssignment.TransferredOn = DateTime.UtcNow;
            currentAssignment.HandoverRemarks = trimmedRemarks;
        }

        var nextAssignmentId = proposal.OfficerAssignments.Count == 0
            ? 1
            : proposal.OfficerAssignments.Max(a => a.AssignmentId) + 1;

        proposal.OfficerAssignments.Add(new OfficerAssignment
        {
            AssignmentId = nextAssignmentId,
            ProposalId = proposalId,
            OfficerId = newOfficer.OfficerId,
            OfficerName = newOfficer.FullName,
            AssignedRole = assignedRole,
            IsCurrentOwner = true,
            AssignedBy = actor.ActorId,
            AssignedByName = actor.FullName,
            AssignedOn = DateTime.UtcNow,
            HandoverRemarks = trimmedRemarks
        });

        await _proposalRepo.UpdateAsync(proposal, cancellationToken).ConfigureAwait(false);

        var oldLabel = oldOfficer is not null ? $"{oldOfficer.FullName} (#{oldOfficer.OfficerId})" : $"#{oldOfficerId}";
        var newLabel = $"{newOfficer.FullName} (#{newOfficer.OfficerId})";

        await _auditAndEmail.LogAuditAsync(
            proposalId,
            "OFFICER_HANDOVER",
            assignedRole.ToString(),
            oldLabel,
            $"{newLabel} | Remarks: {trimmedRemarks}",
            actor,
            ipAddress,
            cancellationToken).ConfigureAwait(false);

        var propRef = proposal.ProposalNo ?? $"APP-#{proposal.ProposalId:D4}";
        var toRecipients = oldOfficer is not null
            ? $"{newOfficer.EmailId}, {oldOfficer.EmailId}"
            : newOfficer.EmailId;
        var ccRecipients = GetHouAndEdEmails(proposal, officers);

        await _auditAndEmail.QueueSimulatedEmailAsync(
            proposalId,
            propRef,
            toRecipients,
            ccRecipients,
            $"[PIEP Officer Handover] {assignedRole} Ownership Transferred - {propRef}",
            $"<p><strong>{actor.FullName} ({actor.RoleLabel})</strong> executed a formal Officer Handover for <strong>{proposal.ProjectName}</strong> ({propRef}).</p>" +
            $"<p><strong>Role:</strong> <code>{assignedRole}</code><br/>" +
            $"<strong>Outgoing Officer:</strong> {oldLabel}<br/>" +
            $"<strong>Incoming Officer:</strong> {newLabel}<br/>" +
            $"<strong>Handover Remarks:</strong> {trimmedRemarks}</p>" +
            $"<p class=\"mb-0\"><em>All historical queries, documents, and chat threads remain preserved under full audit trail.</em></p>",
            "SP_TRANSFER_OFFICER_RIGHTS",
            cancellationToken).ConfigureAwait(false);

        return (true, "SUCCESS");
    }

    public string GenerateMakerCheckerESignHash(int threadId, int batchNo, string checkerName, DateTime signedOnUtc)
    {
        var payload = $"PIEP-ESIGN|T{threadId}|B{batchNo}|{checkerName}|{signedOnUtc:O}";
        var hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(payload));
        return $"SHA256-ESIGN-{Convert.ToHexString(hashBytes)[..24]}";
    }

    private static string GetCompanyEmails(BorrowerCompany? company, string fallback)
    {
        if (company is null || company.Delegates.Count == 0) return fallback;
        var list = company.Delegates.Where(d => d.IsActive).Select(d => d.EmailId).Distinct().ToList();
        return list.Count > 0 ? string.Join(", ", list) : fallback;
    }

    private static string GetHouAndEdEmails(LoanProposal proposal, List<PfcOfficer> officers)
    {
        var cc = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        var assignedIds = proposal.OfficerAssignments
            .Where(a => a.IsCurrentOwner && (a.AssignedRole == AssignedOfficerRole.ED || a.AssignedRole == AssignedOfficerRole.HOU))
            .Select(a => a.OfficerId)
            .ToHashSet();

        foreach (var off in officers.Where(o => assignedIds.Contains(o.OfficerId)))
        {
            cc.Add(off.EmailId);
        }

        // Ensure both HOU & ED are always present in CC per workflow policy
        var hou = officers.FirstOrDefault(o => o.DesignationRole == OfficerDesignationRole.HOU && o.IsActive);
        if (hou is not null) cc.Add(hou.EmailId);

        var targetEdUnit = proposal.TechnologyType == TechnologyType.NEW_TECH_BDU ? OfficerUnit.BDU : OfficerUnit.PROJECT;
        var ed = officers.FirstOrDefault(o => o.DesignationRole == OfficerDesignationRole.ED && o.UnitName == targetEdUnit && o.IsActive);
        if (ed is not null) cc.Add(ed.EmailId);

        return cc.Count > 0 ? string.Join(", ", cc) : "hou.projects@pfcindia.com, ed.projects@pfcindia.com";
    }
}
