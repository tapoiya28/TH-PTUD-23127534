using QTKD.API.DTOs;

namespace QTKD.API.Interfaces;

public interface IQtkdService
{
    Task<IReadOnlyList<CustomerDto>> GetCustomersAsync(CancellationToken ct);
    Task<CustomerDto> GetCustomerAsync(int id, CancellationToken ct);
    Task<CustomerDto> CreateCustomerAsync(CreateCustomerDto request, CancellationToken ct);
    Task<CustomerDto> UpdateCustomerAsync(int id, CreateCustomerDto request, CancellationToken ct);
    Task<IReadOnlyList<ContractDto>> GetContractsAsync(CancellationToken ct);
    Task<ContractDto> GetContractAsync(int id, CancellationToken ct);
    Task<ContractDto> CreateContractAsync(CreateContractDto request, CancellationToken ct);
    Task<ContractDto> UpdateContractDatesAsync(int id, UpdateContractDatesDto request, CancellationToken ct);
    Task<ContractDto> UpdateContractDetailsAsync(int id, UpdateContractDetailsDto request, CancellationToken ct);
    Task<ContractDto> SubmitContractAsync(int id, CancellationToken ct);
    Task<IReadOnlyList<PriceListDto>> GetPriceListsAsync(CancellationToken ct);
    Task<PriceListDto> GetPriceListAsync(int id, CancellationToken ct);
    Task<IReadOnlyList<PriceItemDto>> GetPriceItemsAsync(int priceListId, CancellationToken ct);
    Task<PriceListDto> CreatePriceListAsync(CreatePriceListDto request, CancellationToken ct);
    Task<PriceItemDto> CreatePriceItemAsync(int priceListId, CreatePriceItemDto request, CancellationToken ct);
    Task<PriceItemDto> GetPriceItemAsync(int priceListId, string serviceCode, CancellationToken ct);
}
