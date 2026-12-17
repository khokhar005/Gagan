using PIEP.DAL.Interfaces;
using PIEP.DAL.Storage;
using PIEP.Models.Entities;

namespace PIEP.DAL.Repositories;

public class JsonBorrowerRepository : IBorrowerRepository
{
    private readonly JsonFileStore<BorrowerCompany> _companyStore;
    private readonly JsonFileStore<PfcOfficer> _officerStore;

    public JsonBorrowerRepository(JsonStorageOptions options)
    {
        _companyStore = new JsonFileStore<BorrowerCompany>(options.GetFilePath("borrowers.json"));
        _officerStore = new JsonFileStore<PfcOfficer>(options.GetFilePath("officers.json"));
    }

    public async Task<List<BorrowerCompany>> GetAllCompaniesAsync(CancellationToken cancellationToken = default)
    {
        var items = await _companyStore.ReadAllAsync(cancellationToken).ConfigureAwait(false);
        return items.OrderBy(c => c.CompanyName).ToList();
    }

    public async Task<BorrowerCompany?> GetCompanyByIdAsync(int companyId, CancellationToken cancellationToken = default)
    {
        var items = await _companyStore.ReadAllAsync(cancellationToken).ConfigureAwait(false);
        return items.FirstOrDefault(c => c.CompanyId == companyId);
    }

    public Task<BorrowerCompany> AddCompanyAsync(BorrowerCompany company, CancellationToken cancellationToken = default)
    {
        return _companyStore.MutateAsync(items =>
        {
            company.CompanyId = items.Count == 0 ? 1 : items.Max(c => c.CompanyId) + 1;
            company.CreatedOn = DateTime.UtcNow;
            items.Add(company);
            return company;
        }, cancellationToken);
    }

    public Task<BorrowerCompany> UpdateCompanyAsync(BorrowerCompany company, CancellationToken cancellationToken = default)
    {
        return _companyStore.MutateAsync(items =>
        {
            var idx = items.FindIndex(c => c.CompanyId == company.CompanyId);
            if (idx < 0)
                throw new KeyNotFoundException($"Borrower company #{company.CompanyId} not found.");

            company.ModifiedOn = DateTime.UtcNow;
            items[idx] = company;
            return company;
        }, cancellationToken);
    }

    public async Task<List<PfcOfficer>> GetAllOfficersAsync(CancellationToken cancellationToken = default)
    {
        var items = await _officerStore.ReadAllAsync(cancellationToken).ConfigureAwait(false);
        return items.OrderBy(o => o.FullName).ToList();
    }
}
