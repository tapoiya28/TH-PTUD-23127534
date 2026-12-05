using QTKD.API.Entities;

namespace QTKD.API.Repositories;

public interface IQtkdRepository
{
    Task<List<Customer>> GetCustomersAsync(CancellationToken ct);
    Task<Customer?> GetCustomerAsync(int id, CancellationToken ct);
    Task AddCustomerAsync(Customer customer, CancellationToken ct);
    Task<List<Contract>> GetContractsAsync(CancellationToken ct);
    Task<Contract?> GetContractAsync(int id, bool tracked, CancellationToken ct);
    Task AddContractAsync(Contract contract, CancellationToken ct);
    Task SaveContractAsync(Contract contract, CancellationToken ct);
    Task<List<PriceList>> GetPriceListsAsync(CancellationToken ct);
}
