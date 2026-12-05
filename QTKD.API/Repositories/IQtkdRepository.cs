using QTKD.API.Entities;

namespace QTKD.API.Repositories;

public interface IQtkdRepository
{
    Task<List<Customer>> GetCustomersAsync(CancellationToken ct);
    Task<Customer?> GetCustomerAsync(int id, CancellationToken ct);
    Task AddCustomerAsync(Customer customer, CancellationToken ct);
    Task<Customer?> GetCustomerForUpdateAsync(int id, CancellationToken ct);
    Task SaveCustomerAsync(CancellationToken ct);
    Task<List<Contract>> GetContractsAsync(CancellationToken ct);
    Task<Contract?> GetContractAsync(int id, bool tracked, CancellationToken ct);
    Task AddContractAsync(Contract contract, CancellationToken ct);
    Task SaveContractAsync(Contract contract, CancellationToken ct);
    Task<List<PriceList>> GetPriceListsAsync(CancellationToken ct);
    Task<PriceList?> GetPriceListAsync(int id, CancellationToken ct);
    Task<List<PriceItem>?> GetPriceItemsAsync(int priceListId, CancellationToken ct);
    Task<bool> PriceListExistsAsync(int id, CancellationToken ct);
    Task AddPriceListAsync(PriceList list, CancellationToken ct);
    Task AddPriceItemAsync(PriceItem item, CancellationToken ct);
    Task<PriceItem?> GetPriceItemAsync(int priceListId, string serviceCode, CancellationToken ct);
}
