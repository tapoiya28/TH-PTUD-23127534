namespace QTKD.API.Entities;

public enum CustomerStatus { Active, Inactive }

public sealed class Customer
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public string? TaxCode { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Address { get; set; }
    public CustomerStatus Status { get; set; } = CustomerStatus.Active;
}
