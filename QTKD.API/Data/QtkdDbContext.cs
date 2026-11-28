using Microsoft.EntityFrameworkCore;
using QTKD.API.Entities;

namespace QTKD.API.Data;

public sealed class QtkdDbContext(DbContextOptions<QtkdDbContext> options) : DbContext(options)
{
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Contract> Contracts => Set<Contract>();
    public DbSet<PriceList> PriceLists => Set<PriceList>();
    public DbSet<PriceItem> PriceItems => Set<PriceItem>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        var customer = model.Entity<Customer>();
        customer.Property(x => x.Name).HasMaxLength(200);
        customer.Property(x => x.Status).HasConversion<string>().HasMaxLength(24);

        var contract = model.Entity<Contract>();
        contract.Property(x => x.ContractNo).HasMaxLength(40);
        contract.HasIndex(x => x.ContractNo).IsUnique();
        contract.Property(x => x.Status).HasConversion<string>().HasMaxLength(24);
        contract.Property(x => x.Version).IsConcurrencyToken();
        contract.HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);
        contract.ToTable(table =>
        {
            table.HasCheckConstraint("CK_Contracts_DateRange", """
                "StartDate" IS NULL OR "EndDate" IS NULL OR "StartDate" <= "EndDate"
                """);
            table.HasCheckConstraint("CK_Contracts_Submission", """
                ("Status" = 'Draft' AND "SubmittedAt" IS NULL) OR
                ("Status" = 'PendingApproval' AND "StartDate" IS NOT NULL
                 AND "EndDate" IS NOT NULL AND "SubmittedAt" IS NOT NULL)
                """);
        });

        var priceList = model.Entity<PriceList>();
        priceList.Property(x => x.Name).HasMaxLength(200);
        priceList.HasMany(x => x.Items).WithOne().HasForeignKey(x => x.PriceListId)
            .OnDelete(DeleteBehavior.Cascade);

        var priceItem = model.Entity<PriceItem>();
        priceItem.HasKey(x => new { x.PriceListId, x.ServiceCode });
        priceItem.Property(x => x.ServiceCode).HasMaxLength(40);
        priceItem.Property(x => x.UnitPrice).HasPrecision(18, 2);
        priceItem.ToTable(table => table.HasCheckConstraint("CK_PriceItems_UnitPrice", """
            "UnitPrice" >= 0
            """));

        // Negative seed IDs leave the PostgreSQL identity sequences available for API inserts.
        customer.HasData(
            new Customer { Id = -1, Name = "Công ty Minh Phát" },
            new Customer { Id = -2, Name = "Công ty An Bình" });
        contract.HasData(new Contract
        {
            Id = -1, ContractNo = "HD-2026-018", CustomerId = -1,
            StartDate = new DateOnly(2026, 12, 1),
            Version = new Guid("8a7bc3c5-8138-46ae-be84-180d5f9f1674")
        });
        priceList.HasData(new PriceList
        {
            Id = -1, Name = "Bảng giá dịch vụ 2026", EffectiveDate = new DateOnly(2026, 1, 1)
        });
        priceItem.HasData(
            new PriceItem { PriceListId = -1, ServiceCode = "DV-001", UnitPrice = 1500000m },
            new PriceItem { PriceListId = -1, ServiceCode = "DV-002", UnitPrice = 2500000m });
    }
}
