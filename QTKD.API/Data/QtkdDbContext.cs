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
        customer.Property(x => x.TaxCode).HasMaxLength(30);
        customer.Property(x => x.Email).HasMaxLength(254);
        customer.Property(x => x.Phone).HasMaxLength(30);
        customer.Property(x => x.Address).HasMaxLength(500);
        customer.Property(x => x.Status).HasConversion<string>().HasMaxLength(24);

        var contract = model.Entity<Contract>();
        contract.Property(x => x.ContractNo).HasMaxLength(40);
        contract.HasIndex(x => x.ContractNo).IsUnique();
        contract.Property(x => x.Status).HasConversion<string>().HasMaxLength(24);
        contract.Property(x => x.Version).IsConcurrencyToken();
        contract.Property(x => x.Title).HasMaxLength(200);
        contract.Property(x => x.Description).HasMaxLength(2000);
        contract.Property(x => x.TotalValue).HasPrecision(18, 2);
        contract.Property(x => x.Currency).HasMaxLength(3);
        contract.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);
        contract.ToTable(table =>
        {
            table.HasCheckConstraint("CK_Contracts_DateRange", """
                "StartDate" IS NULL OR "EndDate" IS NULL OR "StartDate" <= "EndDate"
                """);
            table.HasCheckConstraint("CK_Contracts_ValueAndCurrency", """
                ("TotalValue" IS NULL AND "Currency" IS NULL) OR
                ("TotalValue" IS NOT NULL AND "TotalValue" >= 0
                 AND "Currency" IS NOT NULL AND "Currency" ~ '^[A-Z]{3}$')
                """);
            table.HasCheckConstraint("CK_Contracts_Submission", """
                ("Status" IN ('Draft', 'RevisionRequested') AND "SubmittedAt" IS NULL) OR
                ("Status" = 'PendingApproval' AND "StartDate" IS NOT NULL
                 AND "EndDate" IS NOT NULL AND "SubmittedAt" IS NOT NULL)
                """);
        });

        var priceList = model.Entity<PriceList>();
        priceList.Property(x => x.Name).HasMaxLength(200);
        priceList.Property(x => x.Description).HasMaxLength(2000);
        priceList.Property(x => x.Currency).HasMaxLength(3);
        priceList.ToTable(table =>
        {
            table.HasCheckConstraint("CK_PriceLists_DateRange", """
                "ExpirationDate" IS NULL OR "ExpirationDate" >= "EffectiveDate"
                """);
            table.HasCheckConstraint("CK_PriceLists_Currency", """
                "Currency" IS NULL OR "Currency" ~ '^[A-Z]{3}$'
                """);
        });
        priceList.HasMany(x => x.Items).WithOne().HasForeignKey(x => x.PriceListId)
            .OnDelete(DeleteBehavior.Cascade);

        var priceItem = model.Entity<PriceItem>();
        priceItem.HasKey(x => new { x.PriceListId, x.ServiceCode });
        priceItem.Property(x => x.ServiceCode).HasMaxLength(40);
        priceItem.Property(x => x.ServiceName).HasMaxLength(200);
        priceItem.Property(x => x.Unit).HasMaxLength(40);
        priceItem.Property(x => x.Description).HasMaxLength(2000);
        priceItem.Property(x => x.UnitPrice).HasPrecision(18, 2);
        priceItem.ToTable(table => table.HasCheckConstraint("CK_PriceItems_UnitPrice", """
            "UnitPrice" >= 0
            """));

        // Negative seed IDs leave the PostgreSQL identity sequences available for API inserts.
        customer.HasData(
            new Customer
            {
                Id = -1, Name = "Công ty Minh Phát",
                Email = "kinhdoanh@minhphat.example", Address = "TP. Hồ Chí Minh"
            },
            new Customer
            {
                Id = -2, Name = "Công ty An Bình",
                Email = "lienhe@anbinh.example", Address = "Hà Nội"
            });
        contract.HasData(new Contract
        {
            Id = -1, ContractNo = "HD-2026-018", CustomerId = -1,
            Title = "Hợp đồng dịch vụ Minh Phát",
            Description = "Hợp đồng mẫu phục vụ kịch bản lập nháp và gửi trình duyệt.",
            StartDate = new DateOnly(2026, 12, 1),
            Version = new Guid("8a7bc3c5-8138-46ae-be84-180d5f9f1674")
        });
        priceList.HasData(new PriceList
        {
            Id = -1, Name = "Bảng giá dịch vụ 2026", EffectiveDate = new DateOnly(2026, 1, 1),
            ExpirationDate = new DateOnly(2026, 12, 31),
            Description = "Bảng giá mẫu cho dịch vụ vận chuyển và lưu kho.", Currency = "VND"
        });
        priceItem.HasData(
            new PriceItem
            {
                PriceListId = -1, ServiceCode = "DV-001", UnitPrice = 1500000m,
                ServiceName = "Vận chuyển nội thành", Unit = "chuyến",
                Description = "Vận chuyển hàng trong phạm vi nội thành."
            },
            new PriceItem
            {
                PriceListId = -1, ServiceCode = "DV-002", UnitPrice = 2500000m,
                ServiceName = "Lưu kho", Unit = "tháng",
                Description = "Lưu kho hàng hóa theo tháng."
            });
    }
}
