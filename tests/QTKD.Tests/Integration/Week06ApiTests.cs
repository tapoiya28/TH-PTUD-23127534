using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using QTKD.API.DTOs;
using QTKD.API.Entities;

namespace QTKD.Tests.Integration;

[Trait("Category", "Integration")]
public sealed class Week06ApiTests(PostgresApiFixture fixture) : IClassFixture<PostgresApiFixture>
{
    private const string Customers = "/api/customers";
    private const string Contracts = "/api/contracts";
    private static readonly DateOnly Start = new(2026, 12, 1);
    private static readonly DateOnly End = new(2027, 11, 30);
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerOptions.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    [Fact]
    public async Task TC01_Create_valid_customer_and_read_back()
    {
        var request = NewCustomer();
        var customer = await CreateCustomerAsync(request);
        var read = await fixture.Client.GetFromJsonAsync<CustomerDto>($"{Customers}/{customer.Id}", JsonOptions);
        Assert.Equal(customer, read);
        var stored = await fixture.WithDatabaseAsync(db => db.Customers.SingleAsync(x => x.Id == customer.Id));
        Assert.Equal(request.Name, stored.Name);
        Assert.Equal(request.TaxCode, stored.TaxCode);
        Assert.Equal(request.Email, stored.Email);
        Assert.Equal(request.Phone, stored.Phone);
        Assert.Equal(request.Address, stored.Address);
        Assert.Equal(CustomerStatus.Active, stored.Status);
    }

    [Fact]
    public async Task TC02_Create_customer_missing_required_fields_is_rejected()
    {
        var request = NewCustomer();
        using var response = await fixture.Client.PostAsJsonAsync(Customers, new { request.Name });
        var error = await AssertProblemAsync(response, HttpStatusCode.BadRequest);
        var fields = error.GetProperty("errors");
        foreach (var name in new[] { "TaxCode", "Email", "Phone", "Address" })
            Assert.Contains(fields.EnumerateObject(), field =>
                string.Equals(field.Name, name, StringComparison.OrdinalIgnoreCase));

        Assert.False(await fixture.WithDatabaseAsync(db => db.Customers.AnyAsync(x => x.Name == request.Name)));
    }

    [Fact]
    public async Task TC03_Edit_draft_and_persist_new_dates()
    {
        var draft = await CreateContractAsync();
        using var response = await fixture.Client.PutAsJsonAsync($"{Contracts}/{draft.Id}/dates",
            new UpdateContractDatesDto(Start, End));
        var updated = await ReadAsync<ContractDto>(response, HttpStatusCode.OK);
        Assert.Equal(ContractStatus.Draft, updated.Status);
        Assert.Equal(End, updated.EndDate);
        var stored = await ReadContractAsync(draft.Id);
        Assert.Equal(End, stored.EndDate);
        Assert.Equal(ContractStatus.Draft, stored.Status);
    }

    [Fact]
    public async Task TC04_Pending_contract_cannot_be_edited()
    {
        var draft = await CreateContractAsync(complete: true);
        await SubmitAsync(draft.Id);
        var before = await ReadContractAsync(draft.Id);
        using var dates = await fixture.Client.PutAsJsonAsync($"{Contracts}/{draft.Id}/dates",
            new UpdateContractDatesDto(Start, End.AddDays(1)));
        await AssertProblemAsync(dates, HttpStatusCode.Conflict);
        using var details = await fixture.Client.PutAsJsonAsync($"{Contracts}/{draft.Id}/details",
            new UpdateContractDetailsDto("Changed", "Changed", null, null));
        await AssertProblemAsync(details, HttpStatusCode.Conflict);
        AssertUnchanged(before, await ReadContractAsync(draft.Id));
    }

    [Theory]
    [InlineData(false, "EndDate")]
    [InlineData(true, "Description")]
    public async Task TC05_Incomplete_submission_preserves_draft(bool hasDates, string missingField)
    {
        var draft = await CreateContractAsync(hasDates: hasDates);
        var before = await ReadContractAsync(draft.Id);
        using var response = await fixture.Client.PostAsync($"{Contracts}/{draft.Id}/submit", null);
        var error = await AssertProblemAsync(response, HttpStatusCode.BadRequest);
        Assert.Contains(missingField, error.GetProperty("detail").GetString());
        AssertUnchanged(before, await ReadContractAsync(draft.Id));
        Assert.Equal(ContractStatus.Draft, before.Status);
        Assert.Null(before.SubmittedAt);
    }

    [Fact]
    public async Task TC06_Week06_demo_completes_draft_submits_and_reads_back()
    {
        var draft = await CreateContractAsync();
        using var failed = await fixture.Client.PostAsync($"{Contracts}/{draft.Id}/submit", null);
        await AssertProblemAsync(failed, HttpStatusCode.BadRequest);
        Assert.Equal(ContractStatus.Draft, (await ReadContractAsync(draft.Id)).Status);

        using var dates = await fixture.Client.PutAsJsonAsync($"{Contracts}/{draft.Id}/dates",
            new UpdateContractDatesDto(Start, End));
        Assert.Equal(End, (await ReadAsync<ContractDto>(dates, HttpStatusCode.OK)).EndDate);
        using var details = await fixture.Client.PutAsJsonAsync($"{Contracts}/{draft.Id}/details",
            new UpdateContractDetailsDto("Service agreement", "Service scope", 1000m, "VND"));
        Assert.Equal("Service scope", (await ReadAsync<ContractDto>(details, HttpStatusCode.OK)).Description);

        var submitted = await SubmitAsync(draft.Id);
        using var read = await fixture.Client.GetAsync($"{Contracts}/{draft.Id}");
        var current = await ReadAsync<ContractDto>(read, HttpStatusCode.OK);
        var stored = await ReadContractAsync(draft.Id);
        Assert.Equal(ContractStatus.PendingApproval, current.Status);
        Assert.Equal(current.Status, stored.Status);
        Assert.Equal(current.SubmittedAt, stored.SubmittedAt);
        Assert.InRange((submitted.SubmittedAt!.Value - stored.SubmittedAt!.Value).Ticks, -9, 9);
        Assert.Equal("Service scope", stored.Description);
        Assert.Equal(1000m, stored.TotalValue);
    }

    [Fact]
    public async Task TC07_Approved_status_in_write_payload_is_rejected()
    {
        var draft = await CreateContractAsync(complete: true);
        var before = await ReadContractAsync(draft.Id);
        using var response = await fixture.Client.PutAsJsonAsync($"{Contracts}/{draft.Id}/details",
            new { title = "Forged approval", description = "Invalid transition", status = "Approved" });
        var problem = await AssertProblemAsync(response, HttpStatusCode.BadRequest);
        Assert.Contains(problem.GetProperty("errors").EnumerateObject(),
            field => field.Name.EndsWith("status", StringComparison.OrdinalIgnoreCase));
        AssertUnchanged(before, await ReadContractAsync(draft.Id));
    }

    [Fact]
    public async Task TC08_Repeated_submit_does_not_write_again()
    {
        var draft = await CreateContractAsync(complete: true);
        await SubmitAsync(draft.Id);
        var before = await ReadContractAsync(draft.Id);
        using var repeated = await fixture.Client.PostAsync($"{Contracts}/{draft.Id}/submit", null);
        var problem = await AssertProblemAsync(repeated, HttpStatusCode.Conflict);
        Assert.Equal("Only draft contracts can be submitted.", problem.GetProperty("detail").GetString());
        AssertUnchanged(before, await ReadContractAsync(draft.Id));
    }

    [Fact]
    public async Task TC08_Concurrent_submissions_only_one_succeeds()
    {
        var draft = await CreateContractAsync(complete: true);
        var path = $"{Contracts}/{draft.Id}/submit";
        var responses = await Task.WhenAll(fixture.Client.PostAsync(path, null), fixture.Client.PostAsync(path, null));
        using var first = responses[0];
        using var second = responses[1];
        var success = Assert.Single(responses, response => response.StatusCode == HttpStatusCode.OK);
        var conflict = Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Conflict);
        var submitted = await ReadAsync<ContractDto>(success, HttpStatusCode.OK);
        await AssertProblemAsync(conflict, HttpStatusCode.Conflict);
        var stored = await ReadContractAsync(draft.Id);
        Assert.Equal(ContractStatus.PendingApproval, stored.Status);
        Assert.InRange((submitted.SubmittedAt!.Value - stored.SubmittedAt!.Value).Ticks, -9, 9);
    }

    private static CreateCustomerDto NewCustomer() =>
        new($"Công ty Minh Phát {Guid.NewGuid():N}", "DEMO-MP-001",
            "kinhdoanh@minhphat.example", "0900000001", "TP. Hồ Chí Minh");

    private async Task<CustomerDto> CreateCustomerAsync(CreateCustomerDto request)
    {
        using var response = await fixture.Client.PostAsJsonAsync(Customers, request);
        var customer = await ReadAsync<CustomerDto>(response, HttpStatusCode.Created);
        Assert.EndsWith($"{Customers}/{customer.Id}", response.Headers.Location?.ToString());
        return customer;
    }

    private async Task<ContractDto> CreateContractAsync(bool complete = false, bool hasDates = false)
    {
        var customer = await CreateCustomerAsync(NewCustomer());
        var request = new CreateContractDto($"HD-{Guid.NewGuid():N}", customer.Id, Start,
            complete || hasDates ? End : null,
            complete ? "Service agreement" : null, complete ? "Service scope" : null);
        using var response = await fixture.Client.PostAsJsonAsync(Contracts, request);
        var contract = await ReadAsync<ContractDto>(response, HttpStatusCode.Created);
        Assert.EndsWith($"{Contracts}/{contract.Id}", response.Headers.Location?.ToString());
        Assert.Equal(ContractStatus.Draft, contract.Status);
        Assert.Equal(customer, contract.Customer);
        var stored = await ReadContractAsync(contract.Id);
        Assert.Equal(request.ContractNo, stored.ContractNo);
        Assert.Equal(customer.Id, stored.CustomerId);
        Assert.Equal(request.EndDate, stored.EndDate);
        return contract;
    }

    private async Task<ContractDto> SubmitAsync(int id)
    {
        using var response = await fixture.Client.PostAsync($"{Contracts}/{id}/submit", null);
        var submitted = await ReadAsync<ContractDto>(response, HttpStatusCode.OK);
        Assert.Equal(ContractStatus.PendingApproval, submitted.Status);
        Assert.NotNull(submitted.SubmittedAt);
        return submitted;
    }

    private Task<Contract> ReadContractAsync(int id) =>
        fixture.WithDatabaseAsync(db => db.Contracts.AsNoTracking().SingleAsync(x => x.Id == id));

    private static async Task<T> ReadAsync<T>(HttpResponseMessage response, HttpStatusCode expected)
    {
        Assert.Equal(expected, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<T>(JsonOptions);
        return Assert.IsType<T>(result);
    }

    private static async Task<JsonElement> AssertProblemAsync(HttpResponseMessage response, HttpStatusCode expected)
    {
        Assert.Equal(expected, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal((int)expected, problem.GetProperty("status").GetInt32());
        return problem;
    }

    private static void AssertUnchanged(Contract before, Contract after)
    {
        Assert.Equal(before.Version, after.Version);
        Assert.Equal(before.Status, after.Status);
        Assert.Equal(before.SubmittedAt, after.SubmittedAt);
        Assert.Equal(before.StartDate, after.StartDate);
        Assert.Equal(before.EndDate, after.EndDate);
        Assert.Equal(before.Title, after.Title);
        Assert.Equal(before.Description, after.Description);
    }
}
