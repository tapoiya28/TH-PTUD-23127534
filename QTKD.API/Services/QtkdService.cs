using QTKD.API.DTOs;
using QTKD.API.Entities;
using QTKD.API.Exceptions;
using QTKD.API.Interfaces;
using QTKD.API.Repositories;

namespace QTKD.API.Services;

public sealed class QtkdService(IQtkdRepository repository) : IQtkdService
{
    public async Task<IReadOnlyList<CustomerDto>> GetCustomersAsync(CancellationToken ct) =>
        (await repository.GetCustomersAsync(ct)).Select(ToDto).ToArray();

    public async Task<CustomerDto> GetCustomerAsync(int id, CancellationToken ct) =>
        ToDto(await FindCustomerAsync(id, ct));

    public async Task<CustomerDto> CreateCustomerAsync(CreateCustomerDto request, CancellationToken ct)
    {
        var customer = new Customer { Name = request.Name.Trim() };
        await repository.AddCustomerAsync(customer, ct);
        return ToDto(customer);
    }

    public async Task<ContractDto> GetContractAsync(int id, CancellationToken ct) =>
        ToDto(await FindContractAsync(id, tracked: false, ct));

    public async Task<ContractDto> CreateContractAsync(CreateContractDto request, CancellationToken ct)
    {
        ValidateDates(request.StartDate, request.EndDate);
        var customer = await FindCustomerAsync(request.CustomerId, ct);
        RequireActiveCustomer(customer);
        var contract = new Contract
        {
            ContractNo = request.ContractNo.Trim(),
            CustomerId = customer.Id,
            StartDate = request.StartDate,
            EndDate = request.EndDate
        };
        await repository.AddContractAsync(contract, ct);
        return ToDto(contract);
    }

    public async Task<ContractDto> UpdateContractDatesAsync(int id, UpdateContractDatesDto request, CancellationToken ct)
    {
        var contract = await FindContractAsync(id, tracked: true, ct);
        RequireDraft(contract);
        ValidateDates(request.StartDate, request.EndDate);
        contract.StartDate = request.StartDate;
        contract.EndDate = request.EndDate;
        await repository.SaveContractAsync(contract, ct);
        return ToDto(contract);
    }

    public async Task<ContractDto> SubmitContractAsync(int id, CancellationToken ct)
    {
        var contract = await FindContractAsync(id, tracked: true, ct);
        RequireDraft(contract);
        if (contract.StartDate is null || contract.EndDate is null)
            throw new BusinessException(400, "StartDate and EndDate are required before submission.");

        RequireActiveCustomer(await FindCustomerAsync(contract.CustomerId, ct));
        contract.Status = ContractStatus.PendingApproval;
        contract.SubmittedAt = DateTimeOffset.UtcNow;
        await repository.SaveContractAsync(contract, ct);
        return ToDto(contract);
    }

    public async Task<IReadOnlyList<PriceListDto>> GetPriceListsAsync(CancellationToken ct) =>
        (await repository.GetPriceListsAsync(ct)).Select(list =>
            new PriceListDto(list.Id, list.Name, list.EffectiveDate, list.Items
                .OrderBy(item => item.ServiceCode, StringComparer.Ordinal)
                .Select(item => new PriceItemDto(item.ServiceCode, item.UnitPrice)).ToArray())).ToArray();

    private async Task<Customer> FindCustomerAsync(int id, CancellationToken ct) =>
        await repository.GetCustomerAsync(id, ct) ?? throw new BusinessException(404, "Customer was not found.");

    private async Task<Contract> FindContractAsync(int id, bool tracked, CancellationToken ct) =>
        await repository.GetContractAsync(id, tracked, ct) ?? throw new BusinessException(404, "Contract was not found.");

    private static void RequireDraft(Contract contract)
    {
        if (contract.Status != ContractStatus.Draft)
            throw new BusinessException(409, "Only draft contracts can be edited or submitted.");
    }

    private static void RequireActiveCustomer(Customer customer)
    {
        if (customer.Status != CustomerStatus.Active)
            throw new BusinessException(409, "Customer must be active.");
    }

    private static void ValidateDates(DateOnly? start, DateOnly? end)
    {
        if (start > end)
            throw new BusinessException(400, "StartDate must be on or before EndDate.");
    }

    private static CustomerDto ToDto(Customer customer) => new(customer.Id, customer.Name, customer.Status);

    private static ContractDto ToDto(Contract contract) => new(contract.Id, contract.ContractNo,
        contract.CustomerId, contract.StartDate, contract.EndDate, contract.Status, contract.SubmittedAt);
}
