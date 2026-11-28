namespace QTKD.API.Entities;

public enum CustomerStatus { Active, Inactive }

public sealed class Customer
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public CustomerStatus Status { get; set; } = CustomerStatus.Active;
}
