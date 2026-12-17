using PIEP.DAL.Storage;
using PIEP.Models.Entities;
using PIEP.Models.Enums;

namespace PIEP.DAL.Seed;

/// <summary>
/// Auto-seeds /App_Data/*.json on first startup with realistic PFC power-sector proposals,
/// strictly adhering to 01_PIEP_SCHEMA_DDL.sql columns/enums and 02_PKG_PIEP_CORE.sql numbering (P/010001).
/// </summary>
public class PiepDataSeeder
{
    private static readonly SemaphoreSlim ResetLock = new(1, 1);
    private readonly JsonStorageOptions _options;

    public PiepDataSeeder(JsonStorageOptions options)
    {
        _options = options;
    }

    /// <summary>
    /// Wipes all /App_Data/*.json files and demo upload folders, then re-seeds the 3 initial PFC sample projects cleanly.
    /// </summary>
    public async Task ResetAndReseedAsync(CancellationToken cancellationToken = default)
    {
        await ResetLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (Directory.Exists(_options.AppDataPath))
            {
                foreach (var jsonFile in Directory.GetFiles(_options.AppDataPath, "*.json"))
                {
                    File.Delete(jsonFile);
                }

                foreach (var tmpFile in Directory.GetFiles(_options.AppDataPath, "*.tmp"))
                {
                    try { File.Delete(tmpFile); } catch { /* ignore */ }
                }

                var uploadsDir = Path.Combine(_options.AppDataPath, "Uploads");
                if (Directory.Exists(uploadsDir))
                {
                    try { Directory.Delete(uploadsDir, recursive: true); } catch { /* ignore */ }
                }
            }

            await SeedAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            ResetLock.Release();
        }
    }

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        if (!Directory.Exists(_options.AppDataPath))
        {
            Directory.CreateDirectory(_options.AppDataPath);
        }

        var now = DateTime.UtcNow;

        var borrowerStore = new JsonFileStore<BorrowerCompany>(_options.GetFilePath("borrowers.json"));
        var officerStore = new JsonFileStore<PfcOfficer>(_options.GetFilePath("officers.json"));
        var proposalStore = new JsonFileStore<LoanProposal>(_options.GetFilePath("proposals.json"));
        var queryStore = new JsonFileStore<InfoRequestThread>(_options.GetFilePath("queries.json"));
        var docStore = new JsonFileStore<ProjectDocument>(_options.GetFilePath("documents.json"));
        var chatStore = new JsonFileStore<ChatMessage>(_options.GetFilePath("chat_messages.json"));
        var auditStore = new JsonFileStore<AuditLog>(_options.GetFilePath("audit_logs.json"));
        var emailStore = new JsonFileStore<EmailNotification>(_options.GetFilePath("emails.json"));

        await borrowerStore.SeedIfMissingAsync(() => BuildBorrowerCompanies(now), cancellationToken).ConfigureAwait(false);
        await officerStore.SeedIfMissingAsync(() => BuildPfcOfficers(now), cancellationToken).ConfigureAwait(false);
        await proposalStore.SeedIfMissingAsync(() => BuildProposals(now), cancellationToken).ConfigureAwait(false);
        await queryStore.SeedIfMissingAsync(() => BuildQueries(now), cancellationToken).ConfigureAwait(false);
        await docStore.SeedIfMissingAsync(() => BuildDocuments(now), cancellationToken).ConfigureAwait(false);
        await chatStore.SeedIfMissingAsync(() => BuildChatMessages(now), cancellationToken).ConfigureAwait(false);
        await auditStore.SeedIfMissingAsync(() => BuildAuditLogs(now), cancellationToken).ConfigureAwait(false);
        await emailStore.SeedIfMissingAsync(() => BuildSimulatedEmails(now), cancellationToken).ConfigureAwait(false);
    }

    private static List<BorrowerCompany> BuildBorrowerCompanies(DateTime now) => new()
    {
        new BorrowerCompany
        {
            CompanyId = 1,
            CompanyName = "Chhattisgarh Vidyut Utpadan Nigam Ltd. (CVUNL)",
            CinNumber = "U40101CT2008SGC020996",
            PanNumber = "AADCC4821M",
            Sector = "STATE SECTOR",
            StateName = "Chhattisgarh",
            RegisteredAddress = "Vidyut Seva Bhawan, Danganiya, Raipur - 492013, Chhattisgarh",
            IsActive = true,
            CreatedBy = "SYSTEM_SEED",
            CreatedOn = now.AddDays(-95),
            Delegates = new List<BorrowerUser>
            {
                new()
                {
                    UserId = 101, CompanyId = 1, FullName = "Rajeshwar Deshmukh",
                    Department = "Corporate", Designation = "Director (Finance) & Auth Signatory",
                    EmailId = "dir.finance@cvunl.gov.in", ContactNo = "+91-98261-44102",
                    RoleType = BorrowerRoleType.CHECKER_AUTH, CreatedOn = now.AddDays(-95)
                },
                new()
                {
                    UserId = 102, CompanyId = 1, FullName = "Ananya Verma",
                    Department = "Finance", Designation = "Dy. General Manager (Project Finance)",
                    EmailId = "ananya.verma@cvunl.gov.in", ContactNo = "+91-98261-44119",
                    RoleType = BorrowerRoleType.MAKER, CreatedOn = now.AddDays(-94)
                },
                new()
                {
                    UserId = 103, CompanyId = 1, FullName = "Prakash Tiwari",
                    Department = "Project", Designation = "Chief Engineer (Thermal Projects)",
                    EmailId = "ce.thermal@cvunl.gov.in", ContactNo = "+91-98261-44188",
                    RoleType = BorrowerRoleType.SUB_DELEGATE, CreatedOn = now.AddDays(-90)
                }
            }
        },
        new BorrowerCompany
        {
            CompanyId = 2,
            CompanyName = "SuryaShakti Green Energy Pvt. Ltd. (SPV)",
            CinNumber = "U40106RJ2022PTC081472",
            PanNumber = "ABBCS7194K",
            Sector = "PRIVATE SECTOR",
            StateName = "Rajasthan",
            RegisteredAddress = "Plot 14, Renewable Energy Park, Tonk Road, Jaipur - 302018, Rajasthan",
            IsActive = true,
            CreatedBy = "SYSTEM_SEED",
            CreatedOn = now.AddDays(-120),
            Delegates = new List<BorrowerUser>
            {
                new()
                {
                    UserId = 201, CompanyId = 2, FullName = "Vikramaditya Rathore",
                    Department = "Corporate", Designation = "Chief Financial Officer (Auth Signatory)",
                    EmailId = "cfo@suryashaktigreen.in", ContactNo = "+91-98290-77301",
                    RoleType = BorrowerRoleType.CHECKER_AUTH, CreatedOn = now.AddDays(-120)
                },
                new()
                {
                    UserId = 202, CompanyId = 2, FullName = "Neha Kulkarni",
                    Department = "Finance", Designation = "AVP - Structured Finance",
                    EmailId = "neha.kulkarni@suryashaktigreen.in", ContactNo = "+91-98290-77315",
                    RoleType = BorrowerRoleType.MAKER, CreatedOn = now.AddDays(-118)
                }
            }
        },
        new BorrowerCompany
        {
            CompanyId = 3,
            CompanyName = "Western Grid Transmission Infrastructure Ltd.",
            CinNumber = "U40300GJ2021PLC124590",
            PanNumber = "AACCW9031R",
            Sector = "PRIVATE SECTOR",
            StateName = "Gujarat",
            RegisteredAddress = "Tower B, GIFT City Financial Zone, Gandhinagar - 382355, Gujarat",
            IsActive = true,
            CreatedBy = "SYSTEM_SEED",
            CreatedOn = now.AddDays(-280),
            Delegates = new List<BorrowerUser>
            {
                new()
                {
                    UserId = 301, CompanyId = 3, FullName = "Siddharth Mehta",
                    Department = "Corporate", Designation = "Managing Director & Auth Signatory",
                    EmailId = "md@westerngridtrans.in", ContactNo = "+91-98250-61200",
                    RoleType = BorrowerRoleType.CHECKER_AUTH, CreatedOn = now.AddDays(-280)
                },
                new()
                {
                    UserId = 302, CompanyId = 3, FullName = "Karan Joshi",
                    Department = "Project", Designation = "VP - Transmission Monitoring",
                    EmailId = "karan.joshi@westerngridtrans.in", ContactNo = "+91-98250-61244",
                    RoleType = BorrowerRoleType.MAKER, CreatedOn = now.AddDays(-275)
                }
            }
        }
    };

    private static List<PfcOfficer> BuildPfcOfficers(DateTime now) => new()
    {
        new() { OfficerId = 1, EmpCode = "PFC0101", FullName = "Sh. Arvind Kumar Sharma", UnitName = OfficerUnit.PROJECT, DesignationRole = OfficerDesignationRole.ED, EmailId = "ed.projects@pfcindia.com", IsActive = true, LastSyncedOn = now },
        new() { OfficerId = 2, EmpCode = "PFC0102", FullName = "Smt. Meenakshi Nair", UnitName = OfficerUnit.BDU, DesignationRole = OfficerDesignationRole.ED, EmailId = "ed.bdu@pfcindia.com", IsActive = true, LastSyncedOn = now },
        new() { OfficerId = 3, EmpCode = "PFC0204", FullName = "Sh. Sanjay Malhotra", UnitName = OfficerUnit.PROJECT, DesignationRole = OfficerDesignationRole.HOU, EmailId = "hou.projects@pfcindia.com", ReportingEmpCode = "PFC0101", IsActive = true, LastSyncedOn = now },
        new() { OfficerId = 4, EmpCode = "PFC0312", FullName = "Sh. Deepak Chaturvedi", UnitName = OfficerUnit.EA, DesignationRole = OfficerDesignationRole.DEALING_OFFICER, EmailId = "ea.appraisal@pfcindia.com", ReportingEmpCode = "PFC0204", IsActive = true, LastSyncedOn = now },
        new() { OfficerId = 5, EmpCode = "PFC0348", FullName = "Ms. Ritika Sengupta", UnitName = OfficerUnit.PROJECT, DesignationRole = OfficerDesignationRole.DEALING_OFFICER, EmailId = "proj.officer@pfcindia.com", ReportingEmpCode = "PFC0204", IsActive = true, LastSyncedOn = now },
        new() { OfficerId = 6, EmpCode = "PFC0409", FullName = "Sh. Harishankar Iyer", UnitName = OfficerUnit.LEGAL, DesignationRole = OfficerDesignationRole.LEGAL_OFFICER, EmailId = "legal.unit@pfcindia.com", ReportingEmpCode = "PFC0101", IsActive = true, LastSyncedOn = now }
    };

    private static List<LoanProposal> BuildProposals(DateTime now) => new()
    {
        // PROPOSAL 1: ED_ROUTED (Conventional Thermal — Pending Dual-Unit Approval; ProposalNo is null until both units accept)
        new LoanProposal
        {
            ProposalId = 1,
            CompanyId = 1,
            CompanyName = "Chhattisgarh Vidyut Utpadan Nigam Ltd. (CVUNL)",
            Sector = "STATE SECTOR",
            StateName = "Chhattisgarh",
            ProposalNo = null, // Will auto-generate P/010003 when Project Unit also marks ACCEPTED
            LoanNo = null,
            ProjectName = "1,320 MW (2x660 MW) Supercritical Thermal Power Project - Phase II, Korba",
            TechnologyType = TechnologyType.CONVENTIONAL,
            SchemeType = "Generation - Thermal",
            SubSchemeType = "Supercritical Expansion (FGD Compliant)",
            ProposalCostCr = 9480.00m,
            AmountSoughtCr = 6636.00m,
            IsOnlineFasc = false,
            CurrentStage = ProposalStage.ED_ROUTED,
            IpfsSyncStatus = "PENDING",
            ReceiptDate = now.AddDays(-6),
            SubmittedByUserId = 101,
            SubmittedByName = "Rajeshwar Deshmukh",
            CreatedOn = now.AddDays(-6),
            ModifiedOn = now.AddDays(-1),
            UnitReviews = new List<ProposalUnitReview>
            {
                new()
                {
                    ReviewId = 1, ProposalId = 1, UnitType = ReviewUnitType.EA_UNIT,
                    ReviewedByOfficer = 4, ReviewedByName = "Sh. Deepak Chaturvedi",
                    ReviewStatus = ReviewStatus.ACCEPTED,
                    Remarks = "Entity Appraisal & State Utility financial ratios verified. Audited FY25 balance sheet & SERC tariff orders are in order.",
                    ActionDate = now.AddDays(-2)
                },
                new()
                {
                    ReviewId = 2, ProposalId = 1, UnitType = ReviewUnitType.PROJECT_UNIT,
                    ReviewedByOfficer = 5, ReviewedByName = "Ms. Ritika Sengupta",
                    ReviewStatus = ReviewStatus.PENDING,
                    Remarks = "Technical DPR & Coal Linkage (SHAKTI B-I) verification in progress prior to Dual-Unit sign-off.",
                    ActionDate = now.AddDays(-1)
                }
            },
            OfficerAssignments = new List<OfficerAssignment>
            {
                new() { AssignmentId = 1, ProposalId = 1, OfficerId = 1, OfficerName = "Sh. Arvind Kumar Sharma", AssignedRole = AssignedOfficerRole.ED, IsCurrentOwner = true, AssignedBy = null, AssignedByName = "AUTO_ROUTER", AssignedOn = now.AddDays(-6) },
                new() { AssignmentId = 2, ProposalId = 1, OfficerId = 4, OfficerName = "Sh. Deepak Chaturvedi", AssignedRole = AssignedOfficerRole.EA_OFFICER, IsCurrentOwner = true, AssignedBy = 1, AssignedByName = "Sh. Arvind Kumar Sharma", AssignedOn = now.AddDays(-5) },
                new() { AssignmentId = 3, ProposalId = 1, OfficerId = 5, OfficerName = "Ms. Ritika Sengupta", AssignedRole = AssignedOfficerRole.PROJECT_OFFICER, IsCurrentOwner = true, AssignedBy = 3, AssignedByName = "Sh. Sanjay Malhotra", AssignedOn = now.AddDays(-5) }
            },
            FinancialSummary = new LoanFinancialSummary
            {
                SummaryId = 1,
                ProposalId = 1,
                ProjectCostCr = 9480.00m,
                DebtEquityRatio = "70:30",
                SanctionedLoanCr = 0.00m,
                DisbursedAmtCr = 0.00m,
                OutstandingAmtCr = 0.00m,
                CodDate = new DateTime(2029, 3, 31),
                RepaymentStatus = "Pre-Sanction (Door-to-Door 18 Yrs proposed incl. 4 Yr construction)",
                SecurityStatus = "1st Pari-Passu Charge on Project Assets + State Govt. Guarantee + Escrow",
                KeyHighlightNotes = "Auto-routed to ED (Projects) under Conventional Generation norms. Coal linkage tied up with SECL; MoEF&CC EC granted.",
                LastUpdatedOn = now.AddDays(-1)
            }
        },

        // PROPOSAL 2: FASC_SCREENING (Solar/Wind Hybrid — Online FASC = true, Dual-Unit Approved -> P/010002)
        new LoanProposal
        {
            ProposalId = 2,
            CompanyId = 2,
            CompanyName = "SuryaShakti Green Energy Pvt. Ltd. (SPV)",
            Sector = "PRIVATE SECTOR",
            StateName = "Rajasthan",
            ProposalNo = "P/010002",
            LoanNo = null,
            ProjectName = "500 MW ISTS-Connected Solar PV + 100 MWh BESS Hybrid Park, Jaisalmer",
            TechnologyType = TechnologyType.SOLAR_WIND,
            SchemeType = "Renewable Energy",
            SubSchemeType = "Solar PV + Battery Energy Storage (FDRE)",
            ProposalCostCr = 2850.00m,
            AmountSoughtCr = 2137.50m,
            IsOnlineFasc = true,
            CurrentStage = ProposalStage.FASC_SCREENING,
            IpfsSyncStatus = "SYNCED",
            ReceiptDate = now.AddDays(-28),
            SubmittedByUserId = 201,
            SubmittedByName = "Vikramaditya Rathore",
            CreatedOn = now.AddDays(-28),
            ModifiedOn = now.AddHours(-8),
            UnitReviews = new List<ProposalUnitReview>
            {
                new()
                {
                    ReviewId = 3, ProposalId = 2, UnitType = ReviewUnitType.EA_UNIT,
                    ReviewedByOfficer = 4, ReviewedByName = "Sh. Deepak Chaturvedi",
                    ReviewStatus = ReviewStatus.ACCEPTED,
                    Remarks = "Sponsor net worth and SPV credit rating (CRISIL A+) validated under Online FASC norms.",
                    ActionDate = now.AddDays(-22)
                },
                new()
                {
                    ReviewId = 4, ProposalId = 2, UnitType = ReviewUnitType.PROJECT_UNIT,
                    ReviewedByOfficer = 5, ReviewedByName = "Ms. Ritika Sengupta",
                    ReviewStatus = ReviewStatus.ACCEPTED,
                    Remarks = "SECI 25-year PPA (@ Rs. 2.68/kWh) and land lease agreements verified. Proposal No. P/010002 generated.",
                    ActionDate = now.AddDays(-21)
                }
            },
            OfficerAssignments = new List<OfficerAssignment>
            {
                new() { AssignmentId = 4, ProposalId = 2, OfficerId = 3, OfficerName = "Sh. Sanjay Malhotra", AssignedRole = AssignedOfficerRole.HOU, IsCurrentOwner = true, AssignedBy = 1, AssignedByName = "Sh. Arvind Kumar Sharma", AssignedOn = now.AddDays(-27) },
                new() { AssignmentId = 5, ProposalId = 2, OfficerId = 5, OfficerName = "Ms. Ritika Sengupta", AssignedRole = AssignedOfficerRole.PROJECT_OFFICER, IsCurrentOwner = true, AssignedBy = 3, AssignedByName = "Sh. Sanjay Malhotra", AssignedOn = now.AddDays(-26) },
                new() { AssignmentId = 6, ProposalId = 2, OfficerId = 4, OfficerName = "Sh. Deepak Chaturvedi", AssignedRole = AssignedOfficerRole.EA_OFFICER, IsCurrentOwner = true, AssignedBy = 3, AssignedByName = "Sh. Sanjay Malhotra", AssignedOn = now.AddDays(-26) }
            },
            FinancialSummary = new LoanFinancialSummary
            {
                SummaryId = 2,
                ProposalId = 2,
                ProjectCostCr = 2850.00m,
                DebtEquityRatio = "75:25",
                SanctionedLoanCr = 0.00m,
                DisbursedAmtCr = 0.00m,
                OutstandingAmtCr = 0.00m,
                CodDate = new DateTime(2027, 12, 31),
                RepaymentStatus = "Under FASC Screening (Proposed 17.5 Yrs structured quarterly repayment)",
                SecurityStatus = "1st Charge on Movable/Immovable Assets + Pledge of 51% Equity + TRA & DSRA (2 Qtrs)",
                KeyHighlightNotes = "Flagged for Online FASC fast-track route. Two technical/grid connectivity queries currently active with Borrower.",
                LastUpdatedOn = now.AddHours(-8)
            }
        },

        // PROPOSAL 3: ACTIVE_MONITORING (New Tech BDU Corridor — Sanctioned & Disbursing -> P/010001)
        new LoanProposal
        {
            ProposalId = 3,
            CompanyId = 3,
            CompanyName = "Western Grid Transmission Infrastructure Ltd.",
            Sector = "PRIVATE SECTOR",
            StateName = "Gujarat",
            ProposalNo = "P/010001",
            LoanNo = "PFC/LN/2025/08941",
            ProjectName = "765 kV D/C Green Energy Corridor Transmission System (Khavda-Bhuj-Banaskantha) with STATCOM",
            TechnologyType = TechnologyType.NEW_TECH_BDU,
            SchemeType = "Transmission - ISTS",
            SubSchemeType = "TBCB High-Capacity Dynamic Reactive Power (STATCOM)",
            ProposalCostCr = 4620.00m,
            AmountSoughtCr = 3465.00m,
            IsOnlineFasc = false,
            CurrentStage = ProposalStage.ACTIVE_MONITORING,
            IpfsSyncStatus = "SYNCED",
            ReceiptDate = now.AddDays(-210),
            SubmittedByUserId = 301,
            SubmittedByName = "Siddharth Mehta",
            CreatedOn = now.AddDays(-210),
            ModifiedOn = now.AddDays(-3),
            UnitReviews = new List<ProposalUnitReview>
            {
                new()
                {
                    ReviewId = 5, ProposalId = 3, UnitType = ReviewUnitType.EA_UNIT,
                    ReviewedByOfficer = 4, ReviewedByName = "Sh. Deepak Chaturvedi",
                    ReviewStatus = ReviewStatus.ACCEPTED,
                    Remarks = "TBCB TSA revenue profile and consortium sponsor financials approved.",
                    ActionDate = now.AddDays(-195)
                },
                new()
                {
                    ReviewId = 6, ProposalId = 3, UnitType = ReviewUnitType.PROJECT_UNIT,
                    ReviewedByOfficer = 5, ReviewedByName = "Ms. Ritika Sengupta",
                    ReviewStatus = ReviewStatus.ACCEPTED,
                    Remarks = "Routed via ED (BDU) -> HOU. CEA technical clearance and STATCOM OEM guarantees verified. Proposal No. P/010001 generated.",
                    ActionDate = now.AddDays(-194)
                }
            },
            OfficerAssignments = new List<OfficerAssignment>
            {
                new() { AssignmentId = 7, ProposalId = 3, OfficerId = 2, OfficerName = "Smt. Meenakshi Nair", AssignedRole = AssignedOfficerRole.ED, IsCurrentOwner = true, AssignedBy = null, AssignedByName = "AUTO_ROUTER", AssignedOn = now.AddDays(-210) },
                new() { AssignmentId = 8, ProposalId = 3, OfficerId = 5, OfficerName = "Ms. Ritika Sengupta", AssignedRole = AssignedOfficerRole.PROJECT_OFFICER, IsCurrentOwner = true, AssignedBy = 3, AssignedByName = "Sh. Sanjay Malhotra", AssignedOn = now.AddDays(-190) },
                new() { AssignmentId = 9, ProposalId = 3, OfficerId = 6, OfficerName = "Sh. Harishankar Iyer", AssignedRole = AssignedOfficerRole.LEGAL_OFFICER, IsCurrentOwner = true, AssignedBy = 3, AssignedByName = "Sh. Sanjay Malhotra", AssignedOn = now.AddDays(-140) }
            },
            FinancialSummary = new LoanFinancialSummary
            {
                SummaryId = 3,
                ProposalId = 3,
                ProjectCostCr = 4620.00m,
                DebtEquityRatio = "75:25",
                SanctionedLoanCr = 3400.00m,
                DisbursedAmtCr = 1870.00m,
                OutstandingAmtCr = 1870.00m,
                CodDate = new DateTime(2027, 6, 30),
                RepaymentStatus = "Standard / Regular (Interest serviced on time; Principal moratorium active till COD+6M)",
                SecurityStatus = "Perfected: 1st Pari-Passu Charge, TRA executed with SBI, Pledge of 51% Shares completed",
                KeyHighlightNotes = "55% loan disbursed across 3 tranches. Physical progress at 64.2% as per Q2 LIE/PMA report; RoW clearance 91% complete.",
                LastUpdatedOn = now.AddDays(-3)
            },
            Amendments = new List<AmendmentRecord>
            {
                new()
                {
                    AmendmentId = 1, ProposalId = 3, AmendmentDate = now.AddDays(-65),
                    Particulars = "Extension of SCOD for Bay-2 STATCOM Integration by 90 Days",
                    Remarks = "Approved by Competent Authority without cost overrun; revised COD 30-Jun-2027.",
                    DocId = 7, CreatedByOfficer = 6, CreatedByOfficerName = "Sh. Harishankar Iyer", CreatedOn = now.AddDays(-64)
                }
            }
        }
    };

    private static List<InfoRequestThread> BuildQueries(DateTime now) => new()
    {
        new InfoRequestThread
        {
            ThreadId = 1,
            ProposalId = 2,
            StageName = QueryStage.FASC_SCREENING,
            RequestType = QueryRequestType.NEW_INFO,
            SubjectLine = "CTUIL Final GNA Connectivity & Evacuation Line Confirmation",
            QueryText = "Please submit the signed Final Grant of Connectivity (GNA) letter from CTUIL for 500 MW injection at Fatehgarh-III pooling substation along with bay allocation schedule.",
            RaisedByOfficer = 5,
            RaisedByOfficerName = "Ms. Ritika Sengupta",
            ThreadStatus = ThreadStatus.BORROWER_SUBMITTED,
            DueDate = now.AddDays(4),
            CreatedOn = now.AddDays(-9),
            Batches = new List<SubmissionBatch>
            {
                new()
                {
                    BatchId = 1, ThreadId = 1, BatchNo = 1,
                    ResponseRemarks = "CTUIL Final GNA grant letter and Fatehgarh-III bay allocation diagram uploaded and digitally signed by Auth Signatory.",
                    MakerUserId = 202, MakerName = "Neha Kulkarni", MakerSavedOn = now.AddDays(-3),
                    CheckerUserId = 201, CheckerName = "Vikramaditya Rathore", CheckerSignedOn = now.AddDays(-2),
                    ESignHash = "SHA256-ESIGN-9F8A42C1B7E04D6A88C31E5F",
                    BatchStatus = BatchStatus.SUBMITTED_TO_PFC,
                    AttachedDocIds = new List<int> { 4 }
                }
            }
        },
        new InfoRequestThread
        {
            ThreadId = 2,
            ProposalId = 2,
            StageName = QueryStage.FASC_SCREENING,
            RequestType = QueryRequestType.CLARIFICATION,
            SubjectLine = "Independent Solar Irradiance P90 Yield & BESS Degradation Curve",
            QueryText = "Kindly provide the third-party Lender's Independent Engineer (LIE) vetted P75/P90 CUF assessment and 15-year BESS augmentation capex sensitivity in the financial model.",
            RaisedByOfficer = 4,
            RaisedByOfficerName = "Sh. Deepak Chaturvedi",
            ThreadStatus = ThreadStatus.OPEN,
            DueDate = now.AddDays(6),
            CreatedOn = now.AddDays(-4),
            Batches = new List<SubmissionBatch>()
        },
        new InfoRequestThread
        {
            ThreadId = 3,
            ProposalId = 3,
            StageName = QueryStage.MONITORING,
            RequestType = QueryRequestType.PENDING_INFO,
            SubjectLine = "Q3 FY26 LIE/PMA Progress Certificate & RoW Compensation Compliance",
            QueryText = "Ahead of Tranche-4 disbursement (Rs. 480 Cr.), please submit the Q3 FY26 LIE/PMA physical progress report, LFA end-use utilization certificate, and pending forest/RoW clearance matrix.",
            RaisedByOfficer = 5,
            RaisedByOfficerName = "Ms. Ritika Sengupta",
            ThreadStatus = ThreadStatus.CLARIFY,
            DueDate = now.AddDays(3),
            CreatedOn = now.AddDays(-12),
            Batches = new List<SubmissionBatch>
            {
                new()
                {
                    BatchId = 2, ThreadId = 3, BatchNo = 1,
                    ResponseRemarks = "Q3 LIE report submitted; LFA utilization certificate attached for Tranche-3 spend.",
                    MakerUserId = 302, MakerName = "Karan Joshi", MakerSavedOn = now.AddDays(-7),
                    CheckerUserId = 301, CheckerName = "Siddharth Mehta", CheckerSignedOn = now.AddDays(-6),
                    ESignHash = "SHA256-ESIGN-4B21D90E7F1C3A5B22E90D11",
                    BatchStatus = BatchStatus.CLARIFY_RETURNED,
                    OfficerRemarks = "LFA certificate is missing Annexure-B vendor invoice reconciliation for STATCOM supplier. Please resubmit batch.",
                    ReviewedByOfficer = 5,
                    ReviewedByOfficerName = "Ms. Ritika Sengupta",
                    ReviewedOn = now.AddDays(-4),
                    AttachedDocIds = new List<int> { 8 }
                }
            }
        },
        new InfoRequestThread
        {
            ThreadId = 4,
            ProposalId = 3,
            StageName = QueryStage.DETAILED_APPRAISAL,
            RequestType = QueryRequestType.TRANCHE1_FEE,
            SubjectLine = "Execution of Trust & Retention Account (TRA) Agreement & Processing Fee",
            QueryText = "Submit executed TRA Agreement with State Bank of India along with upfront appraisal fee UTR confirmation.",
            RaisedByOfficer = 6,
            RaisedByOfficerName = "Sh. Harishankar Iyer",
            ThreadStatus = ThreadStatus.ACCEPTED_LOGGED,
            DueDate = now.AddDays(-125),
            CreatedOn = now.AddDays(-145),
            ClosedOn = now.AddDays(-132),
            Batches = new List<SubmissionBatch>
            {
                new()
                {
                    BatchId = 3, ThreadId = 4, BatchNo = 1,
                    ResponseRemarks = "Executed TRA agreement and UTR receipt uploaded.",
                    MakerUserId = 302, MakerName = "Karan Joshi", MakerSavedOn = now.AddDays(-135),
                    CheckerUserId = 301, CheckerName = "Siddharth Mehta", CheckerSignedOn = now.AddDays(-134),
                    ESignHash = "SHA256-ESIGN-7C11A58D2E9B04F3AA6210C4",
                    BatchStatus = BatchStatus.ACCEPTED,
                    OfficerRemarks = "Verified and logged in Legal Vault.",
                    ReviewedByOfficer = 6,
                    ReviewedByOfficerName = "Sh. Harishankar Iyer",
                    ReviewedOn = now.AddDays(-132),
                    AttachedDocIds = new List<int> { 6 }
                }
            }
        }
    };

    private static List<ProjectDocument> BuildDocuments(DateTime now) => new()
    {
        new() { DocId = 1, ProposalId = 1, DocCategory = DocCategory.APPLICATION_FORM, PeriodOrRef = "Initial App", Remarks = "Board-approved Loan Application Form", OriginalFileName = "CVUNL_Korba_Phase2_LoanApplication.pdf", StorageRelPath = "uploads/1/CVUNL_Korba_Phase2_LoanApplication.pdf", FileSizeBytes = 4_820_112, Sha256Checksum = "a1b2c3d4e5f60718293a4b5c6d7e8f90", UploadedByRole = DocumentUploaderRole.BORROWER, UploadedById = 102, UploadedByName = "Ananya Verma", UploadedOn = now.AddDays(-6) },
        new() { DocId = 2, ProposalId = 1, DocCategory = DocCategory.DPR, PeriodOrRef = "Rev 2.0", Remarks = "CEA Vetted Detailed Project Report (2x660 MW)", OriginalFileName = "Korba_Supercritical_DPR_Vol1_CEA.pdf", StorageRelPath = "uploads/1/Korba_Supercritical_DPR_Vol1_CEA.pdf", FileSizeBytes = 34_610_940, Sha256Checksum = "b2c3d4e5f60718293a4b5c6d7e8f90a1", UploadedByRole = DocumentUploaderRole.BORROWER, UploadedById = 103, UploadedByName = "Prakash Tiwari", UploadedOn = now.AddDays(-6) },
        new() { DocId = 3, ProposalId = 2, DocCategory = DocCategory.PPA, PeriodOrRef = "SECI Tranche-XI", Remarks = "25-Year Power Purchase Agreement with SECI", OriginalFileName = "SuryaShakti_SECI_500MW_PPA_Signed.pdf", StorageRelPath = "uploads/2/SuryaShakti_SECI_500MW_PPA_Signed.pdf", FileSizeBytes = 12_104_500, Sha256Checksum = "c3d4e5f60718293a4b5c6d7e8f90a1b2", UploadedByRole = DocumentUploaderRole.BORROWER, UploadedById = 202, UploadedByName = "Neha Kulkarni", UploadedOn = now.AddDays(-28) },
        new() { DocId = 4, ProposalId = 2, ThreadId = 1, BatchId = 1, DocCategory = DocCategory.APPROVALS, PeriodOrRef = "CTUIL GNA", Remarks = "Final Grant of Connectivity at Fatehgarh-III", OriginalFileName = "CTUIL_Final_GNA_500MW_FatehgarhIII.pdf", StorageRelPath = "uploads/2/CTUIL_Final_GNA_500MW_FatehgarhIII.pdf", FileSizeBytes = 3_940_220, Sha256Checksum = "d4e5f60718293a4b5c6d7e8f90a1b2c3", UploadedByRole = DocumentUploaderRole.BORROWER, UploadedById = 201, UploadedByName = "Vikramaditya Rathore", UploadedOn = now.AddDays(-2) },
        new() { DocId = 5, ProposalId = 3, DocCategory = DocCategory.SANCTION_LETTER, PeriodOrRef = "PFC/LN/2025/08941", Remarks = "Board Sanction Letter Rs. 3,400 Cr.", OriginalFileName = "PFC_SanctionLetter_WesternGrid_3400Cr.pdf", StorageRelPath = "uploads/3/PFC_SanctionLetter_WesternGrid_3400Cr.pdf", FileSizeBytes = 2_450_800, Sha256Checksum = "e5f60718293a4b5c6d7e8f90a1b2c3d4", UploadedByRole = DocumentUploaderRole.PROJECT_UNIT, UploadedById = 5, UploadedByName = "Ms. Ritika Sengupta", UploadedOn = now.AddDays(-155) },
        new() { DocId = 6, ProposalId = 3, ThreadId = 4, BatchId = 3, DocCategory = DocCategory.TRA_AGREEMENT, PeriodOrRef = "SBI TRA", Remarks = "Executed Trust & Retention Account Agreement", OriginalFileName = "WesternGrid_SBI_TRA_Executed.pdf", StorageRelPath = "uploads/3/WesternGrid_SBI_TRA_Executed.pdf", FileSizeBytes = 18_720_330, Sha256Checksum = "f60718293a4b5c6d7e8f90a1b2c3d4e5", UploadedByRole = DocumentUploaderRole.LEGAL_UNIT, UploadedById = 6, UploadedByName = "Sh. Harishankar Iyer", UploadedOn = now.AddDays(-134) },
        new() { DocId = 7, ProposalId = 3, DocCategory = DocCategory.AMENDMENT, PeriodOrRef = "Amend #1", Remarks = "SCOD Extension Approval Letter (STATCOM Bay-2)", OriginalFileName = "Amendment_01_SCOD_Extension_90Days.pdf", StorageRelPath = "uploads/3/Amendment_01_SCOD_Extension_90Days.pdf", FileSizeBytes = 1_620_410, Sha256Checksum = "0718293a4b5c6d7e8f90a1b2c3d4e5f6", UploadedByRole = DocumentUploaderRole.LEGAL_UNIT, UploadedById = 6, UploadedByName = "Sh. Harishankar Iyer", UploadedOn = now.AddDays(-64) },
        new() { DocId = 8, ProposalId = 3, ThreadId = 3, BatchId = 2, DocCategory = DocCategory.LIE_PMA_REPORT, PeriodOrRef = "Q3 FY26", Remarks = "Quarterly Physical & Financial Progress Report", OriginalFileName = "WesternGrid_LIE_PMA_Report_Q3FY26.pdf", StorageRelPath = "uploads/3/WesternGrid_LIE_PMA_Report_Q3FY26.pdf", FileSizeBytes = 28_910_050, Sha256Checksum = "18293a4b5c6d7e8f90a1b2c3d4e5f607", UploadedByRole = DocumentUploaderRole.BORROWER, UploadedById = 302, UploadedByName = "Karan Joshi", UploadedOn = now.AddDays(-6) }
    };

    private static List<ChatMessage> BuildChatMessages(DateTime now) => new()
    {
        new()
        {
            MessageId = 1, ProposalId = 2, LinkedThreadId = 1,
            ChannelType = ChatChannelType.BORROWER_PFC, SenderType = ChatSenderType.PFC_OFFICER,
            SenderId = 5, SenderName = "Ms. Ritika Sengupta", SenderRole = "Project_Officer",
            MessageText = "Dear Team SuryaShakti, we received your CTUIL GNA submission batch. Could you also confirm if the 100 MWh BESS OEM warranty addendum is ready for FASC review?",
            SentOn = now.AddHours(-18), IpAddress = "10.24.14.88",
            ReadBy = new List<ChatReadReceipt>
            {
                new() { ReceiptId = 1, MessageId = 1, ReaderType = ChatReaderType.BORROWER, ReaderId = 202, ReaderName = "Neha Kulkarni", ReadOn = now.AddHours(-17) }
            }
        },
        new()
        {
            MessageId = 2, ProposalId = 2, LinkedThreadId = 1,
            ChannelType = ChatChannelType.BORROWER_PFC, SenderType = ChatSenderType.BORROWER,
            SenderId = 202, SenderName = "Neha Kulkarni", SenderRole = "BorrowerMaker",
            MessageText = "Good morning Ma'am. Yes, our technical team is finalizing the Tier-1 BESS degradation schedule with the LIE; our CFO will e-sign and upload it under Query #2 by tomorrow afternoon.",
            SentOn = now.AddHours(-16), IpAddress = "103.54.18.21",
            ReadBy = new List<ChatReadReceipt>
            {
                new() { ReceiptId = 2, MessageId = 2, ReaderType = ChatReaderType.PFC_OFFICER, ReaderId = 5, ReaderName = "Ms. Ritika Sengupta", ReadOn = now.AddHours(-15) }
            }
        },
        new()
        {
            MessageId = 3, ProposalId = 2,
            ChannelType = ChatChannelType.INTERNAL_PFC, SenderType = ChatSenderType.PFC_OFFICER,
            SenderId = 4, SenderName = "Sh. Deepak Chaturvedi", SenderRole = "EA_Officer",
            MessageText = "@Ritika - EA note is ready for Online FASC agenda. Once P90 yield and BESS augmentation capex numbers are confirmed, we can push for FASC shortlisting.",
            SentOn = now.AddHours(-10), IpAddress = "10.24.14.62",
            ReadBy = new List<ChatReadReceipt>
            {
                new() { ReceiptId = 3, MessageId = 3, ReaderType = ChatReaderType.PFC_OFFICER, ReaderId = 5, ReaderName = "Ms. Ritika Sengupta", ReadOn = now.AddHours(-9) }
            }
        },
        new()
        {
            MessageId = 4, ProposalId = 1,
            ChannelType = ChatChannelType.INTERNAL_PFC, SenderType = ChatSenderType.PFC_OFFICER,
            SenderId = 4, SenderName = "Sh. Deepak Chaturvedi", SenderRole = "EA_Officer",
            MessageText = "EA Unit has marked CVUNL Korba Phase-II as ACCEPTED. Pending Project Unit technical verification to auto-generate the Proposal Number (P/010003).",
            SentOn = now.AddDays(-2), IpAddress = "10.24.14.62"
        },
        new()
        {
            MessageId = 5, ProposalId = 3, LinkedThreadId = 3,
            ChannelType = ChatChannelType.BORROWER_PFC, SenderType = ChatSenderType.BORROWER,
            SenderId = 302, SenderName = "Karan Joshi", SenderRole = "BorrowerMaker",
            MessageText = "Noted Ma'am. We have requested the LFA to append Annexure-B STATCOM vendor invoice reconciliation and will submit Batch #2 shortly.",
            SentOn = now.AddDays(-3), IpAddress = "122.170.44.19"
        }
    };

    private static List<AuditLog> BuildAuditLogs(DateTime now) => new()
    {
        new() { AuditId = 1, ProposalId = 1, EntityName = "LOAN_PROPOSAL", ActionType = "CREATED", OldValue = "SUBMITTED", NewValue = "ED_ROUTED (CONVENTIONAL -> ED Projects)", PerformedByType = "BORROWER", PerformedById = 101, PerformedByRole = "BorrowerChecker", PerformedByName = "Rajeshwar Deshmukh", IpAddress = "103.41.12.88", PerformedOn = now.AddDays(-6) },
        new() { AuditId = 2, ProposalId = 1, EntityName = "UNIT_REVIEW", ActionType = "EA_UNIT_ACCEPTED", OldValue = "PENDING", NewValue = "ACCEPTED (Awaiting PROJECT_UNIT)", PerformedByType = "PFC_OFFICER", PerformedById = 4, PerformedByRole = "EA_Officer", PerformedByName = "Sh. Deepak Chaturvedi", IpAddress = "10.24.14.62", PerformedOn = now.AddDays(-2) },
        new() { AuditId = 3, ProposalId = 2, EntityName = "UNIT_REVIEW", ActionType = "PROJECT_UNIT_ACCEPTED", OldValue = "PENDING", NewValue = "P/010002 (Dual-Unit Approved; Online FASC Enabled)", PerformedByType = "PFC_OFFICER", PerformedById = 5, PerformedByRole = "Project_Officer", PerformedByName = "Ms. Ritika Sengupta", IpAddress = "10.24.14.88", PerformedOn = now.AddDays(-21) },
        new() { AuditId = 4, ProposalId = 2, EntityName = "SUBMISSION_BATCH", ActionType = "CHECKER_ESIGN_SUBMITTED", OldValue = "PENDING_CHECKER", NewValue = "SUBMITTED_TO_PFC [SHA256-ESIGN-9F8A42C1]", PerformedByType = "BORROWER", PerformedById = 201, PerformedByRole = "BorrowerChecker", PerformedByName = "Vikramaditya Rathore", IpAddress = "103.54.18.21", PerformedOn = now.AddDays(-2) },
        new() { AuditId = 5, ProposalId = 3, EntityName = "LOAN_PROPOSAL", ActionType = "LOAN_SANCTIONED", OldValue = "DETAILED_APPRAISAL", NewValue = "ACTIVE_MONITORING (P/010001 | PFC/LN/2025/08941 | Rs. 3,400 Cr.)", PerformedByType = "PFC_OFFICER", PerformedById = 2, PerformedByRole = "ED_BDU", PerformedByName = "Smt. Meenakshi Nair", IpAddress = "10.24.10.15", PerformedOn = now.AddDays(-155) }
    };

    private static List<EmailNotification> BuildSimulatedEmails(DateTime now) => new()
    {
        new()
        {
            EmailId = 1, ProposalId = 1, ProposalRef = "APP-#0001 (Pending Dual-Approval)",
            ToEmails = "ed.projects@pfcindia.com",
            CcEmails = "hou.projects@pfcindia.com, dir.finance@cvunl.gov.in",
            Subject = "[PIEP] New Conventional Thermal Proposal Routed to ED (Projects) - CVUNL Korba 1,320 MW",
            BodyHtml = "<p>A new loan application seeking <strong>&#8377;6,636.00 Cr.</strong> has been submitted by <strong>Chhattisgarh Vidyut Utpadan Nigam Ltd. (CVUNL)</strong> for the <em>1,320 MW Supercritical Thermal Power Project - Phase II, Korba</em>.</p><p>Based on technology classification (<strong>CONVENTIONAL</strong>), PIEP has auto-routed this proposal to <strong>ED (Projects)</strong> for EA &amp; Project Unit assignment.</p>",
            TriggeredByAction = "SP_CREATE_LOAN_PROPOSAL", Status = EmailQueueStatus.SENT,
            CreatedOn = now.AddDays(-6), SentOn = now.AddDays(-6)
        },
        new()
        {
            EmailId = 2, ProposalId = 1, ProposalRef = "APP-#0001 (Pending Dual-Approval)",
            ToEmails = "proj.officer@pfcindia.com, hou.projects@pfcindia.com",
            CcEmails = "ea.appraisal@pfcindia.com",
            Subject = "[PIEP Dual-Unit Gate] EA Unit Accepted CVUNL Korba Phase-II - Awaiting Project Unit Sign-off",
            BodyHtml = "<p><strong>EA Unit (Sh. Deepak Chaturvedi)</strong> has recorded <strong>ACCEPTED</strong> for CVUNL Korba Phase-II.</p><p>Unique Proposal Number (<code>P/010003</code>) will auto-generate immediately upon <strong>Project Unit</strong> concurrence.</p>",
            TriggeredByAction = "SP_SUBMIT_UNIT_REVIEW", Status = EmailQueueStatus.SENT,
            CreatedOn = now.AddDays(-2), SentOn = now.AddDays(-2)
        },
        new()
        {
            EmailId = 3, ProposalId = 2, ProposalRef = "P/010002",
            ToEmails = "cfo@suryashaktigreen.in, neha.kulkarni@suryashaktigreen.in",
            CcEmails = "hou.projects@pfcindia.com, proj.officer@pfcindia.com, ea.appraisal@pfcindia.com",
            Subject = "[PIEP] Proposal Registered: P/010002 (Online FASC Enabled) - SuryaShakti 500 MW Solar + BESS",
            BodyHtml = "<p>Congratulations! Both <strong>EA Unit</strong> and <strong>Project Unit</strong> have accepted your proposal.</p><p>Assigned Proposal No.: <strong>P/010002</strong> | Fast-Track Mode: <strong>Online FASC (SOLAR_WIND)</strong>.</p>",
            TriggeredByAction = "DUAL_UNIT_APPROVED", Status = EmailQueueStatus.SENT,
            CreatedOn = now.AddDays(-21), SentOn = now.AddDays(-21)
        },
        new()
        {
            EmailId = 4, ProposalId = 2, ProposalRef = "P/010002",
            ToEmails = "cfo@suryashaktigreen.in, neha.kulkarni@suryashaktigreen.in",
            CcEmails = "ea.appraisal@pfcindia.com, proj.officer@pfcindia.com",
            Subject = "[PIEP Query #2] Information Request Issued (FASC Screening) - P/010002",
            BodyHtml = "<p><strong>Sh. Deepak Chaturvedi (EA Unit)</strong> has raised a formal clarification request on <strong>P/010002</strong>: <em>Independent Solar Irradiance P90 Yield &amp; BESS Degradation Curve</em>.</p><p>Please have your Maker prepare the response batch and Auth Signatory (Checker) digitally sign &amp; submit before the due date.</p>",
            TriggeredByAction = "INFO_REQUEST_RAISED", Status = EmailQueueStatus.SENT,
            CreatedOn = now.AddDays(-4), SentOn = now.AddDays(-4)
        },
        new()
        {
            EmailId = 5, ProposalId = 3, ProposalRef = "P/010001 / PFC/LN/2025/08941",
            ToEmails = "md@westerngridtrans.in, karan.joshi@westerngridtrans.in",
            CcEmails = "proj.officer@pfcindia.com, legal.unit@pfcindia.com",
            Subject = "[PIEP Monitoring] Batch #1 Returned for Clarification - Q3 FY26 LIE/PMA & LFA Certificate",
            BodyHtml = "<p>Your submission batch for <strong>P/010001 (Western Grid 765 kV Corridor)</strong> has been returned by <strong>Ms. Ritika Sengupta</strong> for clarification: <em>Missing Annexure-B STATCOM vendor invoice reconciliation in LFA certificate</em>.</p>",
            TriggeredByAction = "QUERY_RETURNED_FOR_CLARIFICATION", Status = EmailQueueStatus.SENT,
            CreatedOn = now.AddDays(-4), SentOn = now.AddDays(-4)
        }
    };
}
