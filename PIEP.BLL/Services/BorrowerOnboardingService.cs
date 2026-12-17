using PIEP.BLL.Interfaces;
using PIEP.DAL.Interfaces;
using PIEP.Models.Entities;
using PIEP.Models.ViewModels;

namespace PIEP.BLL.Services;

public class BorrowerOnboardingService : IBorrowerOnboardingService
{
    private readonly IBorrowerRepository _borrowerRepo;
    private readonly IAuditAndEmailService _auditAndEmail;

    public BorrowerOnboardingService(
        IBorrowerRepository borrowerRepo,
        IAuditAndEmailService auditAndEmail)
    {
        _borrowerRepo = borrowerRepo;
        _auditAndEmail = auditAndEmail;
    }

    public Task<List<BorrowerCompany>> GetAllCompaniesAsync(CancellationToken cancellationToken = default)
        => _borrowerRepo.GetAllCompaniesAsync(cancellationToken);

    public Task<BorrowerCompany?> GetCompanyByIdAsync(int companyId, CancellationToken cancellationToken = default)
        => _borrowerRepo.GetCompanyByIdAsync(companyId, cancellationToken);

    public async Task<BorrowerCompany> SaveCompanyAsync(
        SaveCompanyRequest request,
        DemoUserContext actor,
        string ipAddress,
        CancellationToken cancellationToken = default)
    {
        var all = await _borrowerRepo.GetAllCompaniesAsync(cancellationToken).ConfigureAwait(false);
        var cin = request.CinNumber.Trim().ToUpperInvariant();

        var duplicateCin = all.FirstOrDefault(c =>
            c.CompanyId != request.CompanyId &&
            c.CinNumber.Equals(cin, StringComparison.OrdinalIgnoreCase));
        if (duplicateCin is not null)
        {
            throw new InvalidOperationException($"CIN '{cin}' is already registered to {duplicateCin.CompanyName}.");
        }

        if (request.CompanyId == 0)
        {
            var newCompany = new BorrowerCompany
            {
                CompanyName = request.CompanyName.Trim(),
                CinNumber = cin,
                PanNumber = request.PanNumber.Trim().ToUpperInvariant(),
                Sector = request.Sector.Trim().ToUpperInvariant(),
                StateName = request.StateName.Trim(),
                RegisteredAddress = request.RegisteredAddress.Trim(),
                IsActive = request.IsActive,
                CreatedBy = actor.FullName,
                CreatedOn = DateTime.UtcNow
            };

            var saved = await _borrowerRepo.AddCompanyAsync(newCompany, cancellationToken).ConfigureAwait(false);

            await _auditAndEmail.LogAuditAsync(
                null,
                "BORROWER_COMPANY",
                "COMPANY_ONBOARDED",
                null,
                $"{saved.CompanyName} (CIN: {saved.CinNumber})",
                actor,
                ipAddress,
                cancellationToken).ConfigureAwait(false);

            await _auditAndEmail.QueueSimulatedEmailAsync(
                null,
                $"COMP-#{saved.CompanyId:D3}",
                actor.Email,
                "hou.projects@pfcindia.com",
                $"[PIEP Onboarding] New Borrower Entity Registered - {saved.CompanyName}",
                $"<p><strong>{saved.CompanyName}</strong> (CIN: <code>{saved.CinNumber}</code>, Sector: {saved.Sector}, State: {saved.StateName}) has been onboarded to PFC PIEP.</p>",
                "BORROWER_ONBOARDING",
                cancellationToken).ConfigureAwait(false);

            return saved;
        }
        else
        {
            var existing = await _borrowerRepo.GetCompanyByIdAsync(request.CompanyId, cancellationToken).ConfigureAwait(false)
                ?? throw new KeyNotFoundException($"Borrower company #{request.CompanyId} not found.");

            var oldSummary = $"{existing.CompanyName} | {existing.Sector} | {existing.StateName}";
            existing.CompanyName = request.CompanyName.Trim();
            existing.CinNumber = cin;
            existing.PanNumber = request.PanNumber.Trim().ToUpperInvariant();
            existing.Sector = request.Sector.Trim().ToUpperInvariant();
            existing.StateName = request.StateName.Trim();
            existing.RegisteredAddress = request.RegisteredAddress.Trim();
            existing.IsActive = request.IsActive;

            var updated = await _borrowerRepo.UpdateCompanyAsync(existing, cancellationToken).ConfigureAwait(false);

            await _auditAndEmail.LogAuditAsync(
                null,
                "BORROWER_COMPANY",
                "COMPANY_UPDATED",
                oldSummary,
                $"{updated.CompanyName} | {updated.Sector} | {updated.StateName}",
                actor,
                ipAddress,
                cancellationToken).ConfigureAwait(false);

            return updated;
        }
    }

    public async Task<(BorrowerCompany Company, BorrowerUser User)> SaveBorrowerUserAsync(
        SaveBorrowerUserRequest request,
        DemoUserContext actor,
        string ipAddress,
        CancellationToken cancellationToken = default)
    {
        var allCompanies = await _borrowerRepo.GetAllCompaniesAsync(cancellationToken).ConfigureAwait(false);
        var company = allCompanies.FirstOrDefault(c => c.CompanyId == request.CompanyId)
            ?? throw new KeyNotFoundException($"Borrower company #{request.CompanyId} not found.");

        var normalizedEmail = request.EmailId.Trim().ToLowerInvariant();
        var duplicateEmail = allCompanies
            .SelectMany(c => c.Delegates)
            .FirstOrDefault(u =>
                u.UserId != request.UserId &&
                u.EmailId.Equals(normalizedEmail, StringComparison.OrdinalIgnoreCase));

        if (duplicateEmail is not null)
        {
            throw new InvalidOperationException($"Email '{normalizedEmail}' is already assigned to another borrower official.");
        }

        BorrowerUser targetUser;
        string actionType;

        if (request.UserId == 0)
        {
            var maxUserId = allCompanies.SelectMany(c => c.Delegates).Select(u => u.UserId).DefaultIfEmpty(100).Max();
            targetUser = new BorrowerUser
            {
                UserId = maxUserId + 1,
                CompanyId = company.CompanyId,
                FullName = request.FullName.Trim(),
                Department = request.Department.Trim(),
                Designation = request.Designation.Trim(),
                EmailId = normalizedEmail,
                ContactNo = request.ContactNo.Trim(),
                RoleType = request.RoleType,
                IsActive = true,
                CreatedOn = DateTime.UtcNow
            };
            company.Delegates.Add(targetUser);
            actionType = "SUB_DELEGATE_ADDED";
        }
        else
        {
            targetUser = company.Delegates.FirstOrDefault(u => u.UserId == request.UserId)
                ?? throw new KeyNotFoundException($"Official #{request.UserId} not found under {company.CompanyName}.");

            targetUser.FullName = request.FullName.Trim();
            targetUser.Department = request.Department.Trim();
            targetUser.Designation = request.Designation.Trim();
            targetUser.EmailId = normalizedEmail;
            targetUser.ContactNo = request.ContactNo.Trim();
            targetUser.RoleType = request.RoleType;
            actionType = "SUB_DELEGATE_UPDATED";
        }

        var updatedCompany = await _borrowerRepo.UpdateCompanyAsync(company, cancellationToken).ConfigureAwait(false);

        await _auditAndEmail.LogAuditAsync(
            null,
            "BORROWER_USER",
            actionType,
            null,
            $"{targetUser.FullName} ({targetUser.RoleType}) - {targetUser.Department} / {targetUser.EmailId}",
            actor,
            ipAddress,
            cancellationToken).ConfigureAwait(false);

        await _auditAndEmail.QueueSimulatedEmailAsync(
            null,
            $"COMP-#{company.CompanyId:D3}",
            targetUser.EmailId,
            actor.Email,
            $"[PIEP Sub-Delegation] Role {targetUser.RoleType} Assigned - {company.CompanyName}",
            $"<p>Dear <strong>{targetUser.FullName}</strong>,</p>" +
            $"<p>You have been registered as <strong>{targetUser.RoleType}</strong> ({targetUser.Designation}, {targetUser.Department}) for <strong>{company.CompanyName}</strong> on PFC PIEP.</p>",
            actionType,
            cancellationToken).ConfigureAwait(false);

        return (updatedCompany, targetUser);
    }

    public async Task<(BorrowerCompany Company, BorrowerUser User)> ToggleBorrowerUserStatusAsync(
        ToggleBorrowerUserRequest request,
        DemoUserContext actor,
        string ipAddress,
        CancellationToken cancellationToken = default)
    {
        var company = await _borrowerRepo.GetCompanyByIdAsync(request.CompanyId, cancellationToken).ConfigureAwait(false)
            ?? throw new KeyNotFoundException($"Borrower company #{request.CompanyId} not found.");

        var user = company.Delegates.FirstOrDefault(u => u.UserId == request.UserId)
            ?? throw new KeyNotFoundException($"Official #{request.UserId} not found.");

        var oldState = user.IsActive ? "ACTIVE" : "INACTIVE";
        user.IsActive = request.IsActive;
        var newState = user.IsActive ? "ACTIVE" : "INACTIVE";

        var updated = await _borrowerRepo.UpdateCompanyAsync(company, cancellationToken).ConfigureAwait(false);

        var actionType = user.IsActive ? "SUB_DELEGATE_REACTIVATED" : "SUB_DELEGATE_DEACTIVATED";
        await _auditAndEmail.LogAuditAsync(
            null,
            "BORROWER_USER",
            actionType,
            $"{user.FullName}: {oldState}",
            $"{user.FullName}: {newState}",
            actor,
            ipAddress,
            cancellationToken).ConfigureAwait(false);

        await _auditAndEmail.QueueSimulatedEmailAsync(
            null,
            $"COMP-#{company.CompanyId:D3}",
            user.EmailId,
            actor.Email,
            $"[PIEP Access Update] Account {newState} - {company.CompanyName}",
            $"<p>Portal access for <strong>{user.FullName}</strong> ({user.RoleType}) has been marked <strong>{newState}</strong> by {actor.FullName}.</p>",
            actionType,
            cancellationToken).ConfigureAwait(false);

        return (updated, user);
    }
}
