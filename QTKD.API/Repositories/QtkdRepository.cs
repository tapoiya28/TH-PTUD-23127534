using Microsoft.EntityFrameworkCore;
using Npgsql;
using QTKD.API.Data;
using QTKD.API.Entities;
using QTKD.API.Exceptions;

namespace QTKD.API.Repositories;

public sealed class QtkdRepository(QtkdDbContext db) : IQtkdRepository
{
    public Task<List<Customer>> GetCustomersAsync(CancellationToken ct) =>
        db.Customers.AsNoTracking().OrderBy(x => x.Id).ToListAsync(ct);

    public Task<Customer?> GetCustomerAsync(int id, CancellationToken ct) =>
        db.Customers.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);

    public Task<Customer?> GetCustomerForUpdateAsync(int id, CancellationToken ct) =>
        db.Customers.SingleOrDefaultAsync(x => x.Id == id, ct);

    public async Task SaveCustomerAsync(CancellationToken ct)
    {
        await db.SaveChangesAsync(ct);
    }

    public async Task AddCustomerAsync(Customer customer, CancellationToken ct)
    {
        db.Customers.Add(customer);
        await db.SaveChangesAsync(ct);
    }

    public Task<List<Contract>> GetContractsAsync(CancellationToken ct) =>
        db.Contracts.AsNoTracking().Include(x => x.Customer).OrderBy(x => x.Id).ToListAsync(ct);

    public Task<Contract?> GetContractAsync(int id, bool tracked, CancellationToken ct)
    {
        var query = tracked ? db.Contracts.AsTracking() : db.Contracts.AsNoTracking();
        return query.Include(x => x.Customer).SingleOrDefaultAsync(x => x.Id == id, ct);
    }

    public async Task AddContractAsync(Contract contract, CancellationToken ct)
    {
        db.Contracts.Add(contract);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "IX_Contracts_ContractNo" })
        {
            throw new BusinessException(409, "Contract number already exists.");
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.ForeignKeyViolation, ConstraintName: "FK_Contracts_Customers_CustomerId" })
        {
            throw new BusinessException(404, "Customer was not found.");
        }
    }

    public async Task SaveContractAsync(Contract contract, CancellationToken ct)
    {
        contract.Version = Guid.NewGuid();
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new BusinessException(409, "Contract changed during this request. Reload it and retry.");
        }
    }

    public Task<List<PriceList>> GetPriceListsAsync(CancellationToken ct) =>
        db.PriceLists.AsNoTracking().Include(x => x.Items)
            .OrderByDescending(x => x.EffectiveDate).ThenBy(x => x.Id).ToListAsync(ct);

    public Task<PriceList?> GetPriceListAsync(int id, CancellationToken ct) =>
        db.PriceLists.AsNoTracking().Include(x => x.Items).SingleOrDefaultAsync(x => x.Id == id, ct);

    public Task<List<PriceItem>?> GetPriceItemsAsync(int priceListId, CancellationToken ct) =>
        db.PriceLists.AsNoTracking().Where(x => x.Id == priceListId)
            .Select(x => x.Items).SingleOrDefaultAsync(ct);

    public Task<bool> PriceListExistsAsync(int id, CancellationToken ct) =>
        db.PriceLists.AnyAsync(x => x.Id == id, ct);

    public async Task AddPriceListAsync(PriceList list, CancellationToken ct)
    {
        db.PriceLists.Add(list);
        await db.SaveChangesAsync(ct);
    }

    public async Task AddPriceItemAsync(PriceItem item, CancellationToken ct)
    {
        db.PriceItems.Add(item);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.ForeignKeyViolation, ConstraintName: "FK_PriceItems_PriceLists_PriceListId" })
        {
            throw new BusinessException(404, "Price list was not found.");
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "PK_PriceItems" })
        {
            throw new BusinessException(409, "Service code already exists in this price list.");
        }
    }

    public Task<PriceItem?> GetPriceItemAsync(int priceListId, string serviceCode, CancellationToken ct) =>
        db.PriceItems.AsNoTracking()
            .SingleOrDefaultAsync(x => x.PriceListId == priceListId && x.ServiceCode == serviceCode, ct);
}
