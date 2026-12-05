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
        SetCustomerDetails(customer, request);
        await repository.AddCustomerAsync(customer, ct);
        return ToDto(customer);
    }

    public async Task<CustomerDto> UpdateCustomerAsync(int id, CreateCustomerDto request, CancellationToken ct)
    {
        var customer = await repository.GetCustomerForUpdateAsync(id, ct)
            ?? throw new BusinessException(404, "Customer was not found.");
        customer.Name = request.Name.Trim();
        SetCustomerDetails(customer, request);
        await repository.SaveCustomerAsync(ct);
        return ToDto(customer);
    }

    private static void SetCustomerDetails(Customer customer, CreateCustomerDto request)
    {
        customer.TaxCode = request.TaxCode.Trim();
        customer.Email = request.Email.Trim();
        customer.Phone = request.Phone.Trim();
        customer.Address = request.Address.Trim();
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
        RequireEditable(contract);
        ValidateDates(request.StartDate, request.EndDate);
        contract.StartDate = request.StartDate;
        contract.EndDate = request.EndDate;
        await repository.SaveContractAsync(contract, ct);
        return ToDto(contract);
    }

    public async Task<ContractDto> SubmitContractAsync(int id, CancellationToken ct)
    {
        var contract = await FindContractAsync(id, tracked: true, ct);
        if (contract.Status != ContractStatus.Draft)
            throw new BusinessException(409, "Only draft or Revision Requested contracts can be submitted.");
        if (contract.StartDate is null || contract.EndDate is null)
            throw new BusinessException(400, "StartDate and EndDate are required before submission.");

        RequireActiveCustomer(contract.Customer);
        ValidateDates(contract.StartDate, contract.EndDate);
        if (string.IsNullOrWhiteSpace(contract.Title) || string.IsNullOrWhiteSpace(contract.Description))
            throw new BusinessException(400, "Title and Description are required before submission.");

        contract.Status = ContractStatus.PendingApproval;
        contract.SubmittedAt = DateTimeOffset.UtcNow;
        await repository.SaveContractAsync(contract, ct);
        return ToDto(contract);
    }

    public async Task<ContractDto> UpdateContractDetailsAsync(
        int id, UpdateContractDetailsDto request, CancellationToken ct)
    {
        var contract = await FindContractAsync(id, tracked: true, ct);
        RequireEditable(contract);
        SetDetails(contract, request.Title, request.Description, request.TotalValue, request.Currency);
        await repository.SaveContractAsync(contract, ct);
        return ToDto(contract);
    }

    public async Task<IReadOnlyList<PriceListDto>> GetPriceListsAsync(CancellationToken ct) =>
        (await repository.GetPriceListsAsync(ct)).Select(ToDto).ToArray();

    public async Task<PriceListDto> GetPriceListAsync(int id, CancellationToken ct) =>
        ToDto(await repository.GetPriceListAsync(id, ct)
            ?? throw new BusinessException(404, "Price list was not found."));

    public async Task<IReadOnlyList<PriceItemDto>> GetPriceItemsAsync(int priceListId, CancellationToken ct)
    {
        var items = await repository.GetPriceItemsAsync(priceListId, ct)
            ?? throw new BusinessException(404, "Price list was not found.");
        return MapPriceItems(items);
    }

    public async Task<PriceListDto> CreatePriceListAsync(CreatePriceListDto request, CancellationToken ct)
    {
        if (request.EffectiveDate is not { } effectiveDate)
            throw new BusinessException(400, "EffectiveDate is required.");
        if (effectiveDate > request.ExpirationDate)
            throw new BusinessException(400, "ExpirationDate must be on or after EffectiveDate.");

        var list = new PriceList
        {
            Name = request.Name.Trim(),
            EffectiveDate = effectiveDate,
            ExpirationDate = request.ExpirationDate,
            Description = TrimToNull(request.Description),
            Currency = NormalizeCurrency(request.Currency)
        };
        await repository.AddPriceListAsync(list, ct);
        return ToDto(list);
    }

    public async Task<PriceItemDto> CreatePriceItemAsync(
        int priceListId, CreatePriceItemDto request, CancellationToken ct)
    {
        if (request.UnitPrice is not { } unitPrice)
            throw new BusinessException(400, "UnitPrice is required.");
        ValidateAmount(unitPrice, nameof(request.UnitPrice));
        if (!await repository.PriceListExistsAsync(priceListId, ct))
            throw new BusinessException(404, "Price list was not found.");

        var item = new PriceItem
        {
            PriceListId = priceListId,
            ServiceCode = request.ServiceCode,
            UnitPrice = unitPrice,
            ServiceName = TrimToNull(request.ServiceName),
            Unit = TrimToNull(request.Unit),
            Description = TrimToNull(request.Description)
        };
        await repository.AddPriceItemAsync(item, ct);
        return ToDto(item);
    }

    public async Task<PriceItemDto> GetPriceItemAsync(int priceListId, string serviceCode, CancellationToken ct) =>
        ToDto(await repository.GetPriceItemAsync(priceListId, serviceCode, ct)
            ?? throw new BusinessException(404, "Price item was not found in this price list."));

    private static PriceListDto ToDto(PriceList list) => new(list.Id, list.Name, list.EffectiveDate,
        list.ExpirationDate, list.Description, list.Currency, MapPriceItems(list.Items));

    private static PriceItemDto[] MapPriceItems(List<PriceItem> items) =>
        items.OrderBy(item => item.ServiceCode, StringComparer.Ordinal).Select(ToDto).ToArray();

    private static PriceItemDto ToDto(PriceItem item) => new(item.ServiceCode, item.UnitPrice,
        item.ServiceName, item.Unit, item.Description);

    private async Task<Customer> FindCustomerAsync(int id, CancellationToken ct) =>
        await repository.GetCustomerAsync(id, ct) ?? throw new BusinessException(404, "Customer was not found.");

    private async Task<Contract> FindContractAsync(int id, bool tracked, CancellationToken ct) =>
        await repository.GetContractAsync(id, tracked, ct) ?? throw new BusinessException(404, "Contract was not found.");

    private static void RequireEditable(Contract contract)
    {
        if (contract.Status is not (ContractStatus.Draft or ContractStatus.RevisionRequested))
            throw new BusinessException(409, "Only draft contracts or contracts awaiting revision can be edited.");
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
        var currencyCode = NormalizeCurrency(currency);
        if (totalValue.HasValue != (currencyCode is not null))
            throw new BusinessException(400, "Provide both TotalValue and Currency, or leave both blank.");

        if (totalValue is { } amount)
            ValidateAmount(amount, nameof(contract.TotalValue));

        contract.Title = TrimToNull(title);
        contract.Description = TrimToNull(description);
        contract.TotalValue = totalValue;
        contract.Currency = currencyCode;
    }

    private static void ValidateAmount(decimal amount, string field)
    {
        if (amount < 0 || amount > 9999999999999999.99m || decimal.Round(amount, 2) != amount)
            throw new BusinessException(400, $"{field} must be nonnegative and fit numeric(18,2).");
    }

    private static string? NormalizeCurrency(string? currency)
    {
        var code = TrimToNull(currency)?.ToUpperInvariant();
        if (code is not null && (code.Length != 3 || code.Any(c => c is < 'A' or > 'Z')))
            throw new BusinessException(400, "Currency must be a three-letter code.");
        return code;
    }

    private static string? TrimToNull(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static ContractDto ToDto(Contract contract) => ToDto(contract, contract.Customer);

    private static ContractDto ToDto(Contract contract, Customer customer) => new(contract.Id, contract.ContractNo,
        contract.CustomerId, contract.StartDate, contract.EndDate, contract.Status, contract.SubmittedAt,
        contract.Title, contract.Description, contract.TotalValue, contract.Currency, ToDto(customer));
}
