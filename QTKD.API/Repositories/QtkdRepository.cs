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
}
