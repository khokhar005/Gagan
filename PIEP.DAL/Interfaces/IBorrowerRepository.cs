using PIEP.Models.Entities;

namespace PIEP.DAL.Interfaces;

public interface IBorrowerRepository
{
    Task<List<BorrowerCompany>> GetAllCompaniesAsync(CancellationToken cancellationToken = default);
    Task<BorrowerCompany?> GetCompanyByIdAsync(int companyId, CancellationToken cancellationToken = default);
    Task<BorrowerCompany> AddCompanyAsync(BorrowerCompany company, CancellationToken cancellationToken = default);
    Task<BorrowerCompany> UpdateCompanyAsync(BorrowerCompany company, CancellationToken cancellationToken = default);
    Task<List<PfcOfficer>> GetAllOfficersAsync(CancellationToken cancellationToken = default);
}
