using PIEP.Models.Entities;
using PIEP.Models.ViewModels;

namespace PIEP.BLL.Interfaces;

public interface IBorrowerOnboardingService
{
    Task<List<BorrowerCompany>> GetAllCompaniesAsync(CancellationToken cancellationToken = default);
    Task<BorrowerCompany?> GetCompanyByIdAsync(int companyId, CancellationToken cancellationToken = default);

    Task<BorrowerCompany> SaveCompanyAsync(
        SaveCompanyRequest request,
        DemoUserContext actor,
        string ipAddress,
        CancellationToken cancellationToken = default);

    Task<(BorrowerCompany Company, BorrowerUser User)> SaveBorrowerUserAsync(
        SaveBorrowerUserRequest request,
        DemoUserContext actor,
        string ipAddress,
        CancellationToken cancellationToken = default);

    Task<(BorrowerCompany Company, BorrowerUser User)> ToggleBorrowerUserStatusAsync(
        ToggleBorrowerUserRequest request,
        DemoUserContext actor,
        string ipAddress,
        CancellationToken cancellationToken = default);
}
