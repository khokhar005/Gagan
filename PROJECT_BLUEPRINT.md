# Project: PFC Project Information Exchange Portal (PIEP)

## 1. Tech Stack & Strict Architecture
- Framework: ASP.NET Core MVC (.NET 8/10), C#, Razor Views, Bootstrap 5, jQuery, AJAX.
- Real-Time Communication: ASP.NET Core SignalR.
- Database: Oracle Database (use Stored Procedures with SYS_REFCURSOR for all CRUD; use Entity Framework Core or Oracle.ManagedDataAccess strictly for connection management—no inline SQL in C#).
- Architecture: Strict 4-Layer Architecture:
  1. `PIEP.Models`: Pure DTOs, ViewModels, Enums.
  2. `PIEP.DAL`: Repository Pattern calling Stored Procedures with parameterized inputs.
  3. `PIEP.BLL`: Business rules, workflow state machine, email triggers, audit logging.
  4. `PIEP.Web`: Thin MVC Controllers, SignalR Hubs, Razor Views, JS modules.

## 2. Core Functional Modules
1. Borrower Onboarding & Sub-Delegation (Maker / Checker / Sub-delegate roles).
2. Loan Application & Tech-Based Routing (Conventional -> ED EA & Projects; New Tech -> ED BDU -> HOU -> Officers).
3. Dual-Unit Approval (EA Unit + Project Unit must both approve to generate Proposal No. `P/XXXXX`).
4. FASC Screening (with Solar/Wind online route flag) & Detailed Appraisal Query-Response Loop (Maker prepares -> Checker submits -> PFC Officer reviews -> Loop until Accepted).
5. WhatsApp-Style Instant Chat (SignalR): Scoped per ProposalId, dual tabs (Borrower-PFC & Internal-PFC), immutable DB logging, inline file upload, read receipts, PDF export.
6. Lifecycle Document Vault (Sanction, Loan Agmt, TRA, Contracts, Amendments, Disbursements, LIE/LFA/PMA) with chunked upload (>25 MB).
7. Central Project Database & Executive One-Pager + Officer Handover/Transfer module.

## 3. Production-Grade Standards (Enforce on Every File)
- Security: Anti-forgery tokens on all POST/AJAX calls, strict server-side RBAC authorization attributes, MIME/magic-byte file validation, global exception handling middleware with structured Serilog logging.
- Auditability: Every state change, document upload, and chat message must record `CreatedBy`, `CreatedOn`, and `IPAddress`.
- UI/UX: Clean corporate financial dashboard (PFC Navy/Blue theme), responsive tables (DataTables.js), clear status badges, and zero page-reload AJAX interactions for chat and query threads.