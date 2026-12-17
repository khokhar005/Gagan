# PFC Project Information Exchange Portal (PIEP) - Enterprise POC Blueprint

## 1. Architecture & Storage Strategy
- Stack: ASP.NET Core MVC (.NET 8/10), C#, Razor Views, Bootstrap 5, jQuery, AJAX, ASP.NET Core SignalR.
- 4-Layer Solution:
  1. `PIEP.Models`: Domain entities, ViewModels, Enums (Stages, Roles, DocCategories).
  2. `PIEP.DAL`: Repository Interfaces (`IProposalRepository`, `IQueryRepository`, `IChatRepository`, `IDocumentRepository`, `IAuditRepository`) + Thread-safe `JsonFileRepository` implementations storing data in `/App_Data/*.json` using `SemaphoreSlim` and `System.Text.Json`.
  3. `PIEP.BLL`: Workflow state machine, Dual-Unit approval logic, Maker-Checker validation, Audit logging, Mock Email Notification log (displayed in a "Sent Emails Log" bell icon).
  4. `PIEP.Web`: Thin MVC Controllers, `ProposalChatHub` (SignalR), Razor Views, responsive PFC Corporate Navy/Blue UI.

## 2. POC Demo Accelerators
- Include a "Demo Role Switcher" in the header (persisted in Cookie/Session) allowing instant switching between:
  `BorrowerMaker`, `BorrowerChecker`, `ED_Projects`, `ED_BDU`, `HOU`, `EA_Officer`, `Project_Officer`, `Legal_Officer`.
- Auto-seed `/App_Data/` on first run if files do not exist with 3 realistic PFC power-sector proposals across different stages (`ED_ROUTED`, `FASC_SCREENING`, `ACTIVE_MONITORING`), sample financial One-Pager data, and sample chat threads.
- Include a "Simulated Email Alerts" bell drawer in the navbar showing all auto-generated emails (To, CC, Subject, Timestamp) triggered by workflow actions without requiring an SMTP server.

## 3. Core Functional Scope
1. Borrower Onboarding & Sub-Delegation Grid (Auth Signatory + Finance/Project/Corporate delegates).
2. Loan Application Submission & Tech-Based Auto-Routing (Conventional -> ED Projects; Solar/Wind -> Online FASC Flag; New Tech -> ED BDU -> HOU).
3. Dual-Unit Review Gate: Parallel review by EA Unit & Project Unit (Accept / Revise / Reject). Unique Proposal No. (`P/012345`) auto-generates ONLY when both units accept.
4. Iterative Query-Response Loop: PFC raises Information Request -> Borrower Maker drafts & uploads multi-file batch -> Borrower Checker digitally signs (timestamped approval hash) & submits -> PFC Officer reviews (Accept & Log OR Return for Clarification).
5. WhatsApp-Style SignalR Instant Chat: Slide-out drawer per Proposal with dual tabs (`Borrower–PFC` and `Internal PFC Notes`), real-time delivery, file attachment, read receipts, "Promote to Formal Query" button, and "Export Transcript (Print/PDF)".
6. Lifecycle Document Vault: Categorized tabs (Sanction Letter, Loan Agreement, TRA, Project/Revenue Contracts, Amendments, Disbursements, LIE/LFA/PMA quarterly reports) with local file upload (>25 MB enabled).
7. Central Project Database & Executive One-Pager + Officer Handover/Transfer screen.