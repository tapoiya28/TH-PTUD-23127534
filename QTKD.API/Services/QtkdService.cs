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
        var customer = new Customer
        {
            Name = request.Name.Trim(),
            TaxCode = TrimToNull(request.TaxCode),
            Email = TrimToNull(request.Email),
            Phone = TrimToNull(request.Phone),
            Address = TrimToNull(request.Address)
        };
        await repository.AddCustomerAsync(customer, ct);
        return ToDto(customer);
    }

    public async Task<IReadOnlyList<ContractDto>> GetContractsAsync(CancellationToken ct) =>
        (await repository.GetContractsAsync(ct)).Select(ToDto).ToArray();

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
        SetDetails(contract, request.Title, request.Description, request.TotalValue, request.Currency);
        await repository.AddContractAsync(contract, ct);
        return ToDto(contract, customer);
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

        RequireActiveCustomer(contract.Customer);
        contract.Status = ContractStatus.PendingApproval;
        contract.SubmittedAt = DateTimeOffset.UtcNow;
        await repository.SaveContractAsync(contract, ct);
        return ToDto(contract);
    }

    public async Task<ContractDto> UpdateContractDetailsAsync(
        int id, UpdateContractDetailsDto request, CancellationToken ct)
    {
        var contract = await FindContractAsync(id, tracked: true, ct);
        RequireDraft(contract);
        SetDetails(contract, request.Title, request.Description, request.TotalValue, request.Currency);
        await repository.SaveContractAsync(contract, ct);
        return ToDto(contract);
    }

    public async Task<IReadOnlyList<PriceListDto>> GetPriceListsAsync(CancellationToken ct) =>
        (await repository.GetPriceListsAsync(ct)).Select(list =>
            new PriceListDto(list.Id, list.Name, list.EffectiveDate,
                list.ExpirationDate, list.Description, list.Currency, list.Items
                .OrderBy(item => item.ServiceCode, StringComparer.Ordinal)
                .Select(item => new PriceItemDto(item.ServiceCode, item.UnitPrice,
                    item.ServiceName, item.Unit, item.Description)).ToArray())).ToArray();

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

    private static CustomerDto ToDto(Customer customer) => new(customer.Id, customer.Name, customer.Status,
        customer.TaxCode, customer.Email, customer.Phone, customer.Address);

    private static void SetDetails(Contract contract, string? title, string? description,
        decimal? totalValue, string? currency)
    {
        var currencyCode = TrimToNull(currency)?.ToUpperInvariant();
        if (totalValue.HasValue != (currencyCode is not null))
            throw new BusinessException(400, "Provide both TotalValue and Currency, or leave both blank.");

        if (totalValue is { } amount &&
            (amount < 0 || amount > 9999999999999999.99m || decimal.Round(amount, 2) != amount))
            throw new BusinessException(400, "TotalValue must be nonnegative and fit numeric(18,2).");

        if (currencyCode is not null &&
            (currencyCode.Length != 3 || currencyCode.Any(c => c is < 'A' or > 'Z')))
            throw new BusinessException(400, "Currency must be a three-letter code.");

        contract.Title = TrimToNull(title);
        contract.Description = TrimToNull(description);
        contract.TotalValue = totalValue;
        contract.Currency = currencyCode;
    }

    private static string? TrimToNull(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static ContractDto ToDto(Contract contract) => ToDto(contract, contract.Customer);

    private static ContractDto ToDto(Contract contract, Customer customer) => new(contract.Id, contract.ContractNo,
        contract.CustomerId, contract.StartDate, contract.EndDate, contract.Status, contract.SubmittedAt,
        contract.Title, contract.Description, contract.TotalValue, contract.Currency, ToDto(customer));
}
