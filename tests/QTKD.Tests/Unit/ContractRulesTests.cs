using System.Text.Json;
using QTKD.API.DTOs;
using QTKD.API.Entities;
using QTKD.API.Exceptions;
using QTKD.API.Repositories;
using QTKD.API.Services;

namespace QTKD.Tests.Unit;

[Trait("Category", "Unit")]
public sealed class ContractRulesTests
{
    private static readonly DateOnly Start = new(2026, 12, 1);
    private static readonly DateOnly End = new(2026, 12, 31);
    private readonly ContractRepositoryStub repository = new();

    [Theory]
    [InlineData(ContractStatus.Draft)]
    [InlineData(ContractStatus.RevisionRequested)]
    public async Task CTR01_Editable_status_allows_changes(ContractStatus status)
    {
        repository.Contract.Status = status;
        var result = await new QtkdService(repository).UpdateContractDatesAsync(
            1, new(Start, End.AddDays(1)), TestContext);
        Assert.Equal(status, result.Status);
        Assert.Equal(End.AddDays(1), result.EndDate);
        Assert.Equal(1, repository.SaveCount);
    }

    [Fact]
    public async Task CTR01_Pending_approval_rejects_edits()
    {
        repository.Contract.Status = ContractStatus.PendingApproval;
        var service = new QtkdService(repository);
        var dateError = await Assert.ThrowsAsync<BusinessException>(() =>
            service.UpdateContractDatesAsync(1, new(Start, End.AddDays(1)), TestContext));
        var detailError = await Assert.ThrowsAsync<BusinessException>(() =>
            service.UpdateContractDetailsAsync(1, new("Changed", "Changed", null, null), TestContext));
        Assert.Equal(409, dateError.StatusCode);
        Assert.Equal(409, detailError.StatusCode);
        Assert.Equal(End, repository.Contract.EndDate);
        Assert.Equal("Service agreement", repository.Contract.Title);
        Assert.Equal(0, repository.SaveCount);
    }

    [Theory]
    [InlineData("date", 400)]
    [InlineData("reversed", 400)]
    [InlineData("title", 400)]
    [InlineData("description", 400)]
    [InlineData("customer", 409)]
    public async Task CTR02_Incomplete_or_invalid_draft_is_not_saved(string invalidField, int status)
    {
        var contract = repository.Contract;
        switch (invalidField)
        {
            case "date": contract.EndDate = null; break;
            case "reversed": contract.EndDate = Start.AddDays(-1); break;
            case "title": contract.Title = " "; break;
            case "description": contract.Description = null; break;
            case "customer": contract.Customer.Status = CustomerStatus.Inactive; break;
        }

        var error = await Assert.ThrowsAsync<BusinessException>(() =>
            new QtkdService(repository).SubmitContractAsync(1, TestContext));
        Assert.Equal(status, error.StatusCode);
        Assert.Equal(ContractStatus.Draft, contract.Status);
        Assert.Null(contract.SubmittedAt);
        Assert.Equal(0, repository.SaveCount);
    }

    [Fact]
    public async Task CTR02_CTR03_Complete_draft_only_moves_to_pending_approval()
    {
        var service = new QtkdService(repository);
        var result = await service.SubmitContractAsync(1, TestContext);
        Assert.Equal(ContractStatus.PendingApproval, result.Status);
        Assert.NotNull(result.SubmittedAt);
        Assert.Equal(1, repository.SaveCount);

        var error = await Assert.ThrowsAsync<BusinessException>(() => service.SubmitContractAsync(1, TestContext));
        Assert.Equal(409, error.StatusCode);
        Assert.Equal(result.SubmittedAt, repository.Contract.SubmittedAt);
        Assert.Equal(1, repository.SaveCount);
    }

    [Fact]
    public void CTR03_Update_payload_cannot_supply_approved_status()
    {
        const string payload = """{"title":"Test","description":"Test","status":"Approved"}""";
        Assert.Throws<JsonException>(() =>
            JsonSerializer.Deserialize<UpdateContractDetailsDto>(payload, JsonSerializerOptions.Web));
    }

    [Fact]
    public async Task US03_Revision_status_error_identifies_draft_as_the_only_submittable_status()
    {
        repository.Contract.Status = ContractStatus.RevisionRequested;
        var error = await Assert.ThrowsAsync<BusinessException>(() =>
            new QtkdService(repository).SubmitContractAsync(1, TestContext));
        Assert.Equal(409, error.StatusCode);
        Assert.Equal("Only draft contracts can be submitted.", error.Message);
        Assert.Equal(0, repository.SaveCount);
    }

    private static CancellationToken TestContext => CancellationToken.None;

    private sealed class ContractRepositoryStub : IQtkdRepository
    {
        public Contract Contract { get; } = new()
        {
            Id = 1, ContractNo = "UNIT-01", CustomerId = 1,
            Customer = new Customer { Id = 1, Name = "Test customer" },
            StartDate = Start, EndDate = End,
            Title = "Service agreement", Description = "Service scope."
        };

        public int SaveCount { get; private set; }

        public Task<Contract?> GetContractAsync(int id, bool tracked, CancellationToken ct) =>
            Task.FromResult<Contract?>(id == Contract.Id ? Contract : null);

        public Task SaveContractAsync(Contract contract, CancellationToken ct)
        {
            SaveCount++;
            return Task.CompletedTask;
        }

        public Task<List<Customer>> GetCustomersAsync(CancellationToken ct) => throw new NotSupportedException();
        public Task<Customer?> GetCustomerAsync(int id, CancellationToken ct) => throw new NotSupportedException();
        public Task AddCustomerAsync(Customer customer, CancellationToken ct) => throw new NotSupportedException();
        public Task<Customer?> GetCustomerForUpdateAsync(int id, CancellationToken ct) => throw new NotSupportedException();
        public Task SaveCustomerAsync(CancellationToken ct) => throw new NotSupportedException();
        public Task<List<Contract>> GetContractsAsync(CancellationToken ct) => throw new NotSupportedException();
        public Task AddContractAsync(Contract contract, CancellationToken ct) => throw new NotSupportedException();
        public Task<List<PriceList>> GetPriceListsAsync(CancellationToken ct) => throw new NotSupportedException();
        public Task<PriceList?> GetPriceListAsync(int id, CancellationToken ct) => throw new NotSupportedException();
        public Task<List<PriceItem>?> GetPriceItemsAsync(int id, CancellationToken ct) => throw new NotSupportedException();
        public Task<bool> PriceListExistsAsync(int id, CancellationToken ct) => throw new NotSupportedException();
        public Task AddPriceListAsync(PriceList list, CancellationToken ct) => throw new NotSupportedException();
        public Task AddPriceItemAsync(PriceItem item, CancellationToken ct) => throw new NotSupportedException();
        public Task<PriceItem?> GetPriceItemAsync(int id, string code, CancellationToken ct) => throw new NotSupportedException();
    }
}
