namespace QTKD.API.Entities;

public enum ContractStatus { Draft, PendingApproval, RevisionRequested }

public sealed class Contract
{
    public int Id { get; set; }
    public required string ContractNo { get; set; }
    public int CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;
    public string? Title { get; set; }
    public string? Description { get; set; }
    public decimal? TotalValue { get; set; }
    public string? Currency { get; set; }
    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public ContractStatus Status { get; set; } = ContractStatus.Draft;
    public DateTimeOffset? SubmittedAt { get; set; }
    public Guid Version { get; set; } = Guid.NewGuid();
}
