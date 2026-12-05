namespace QTKD.API.Entities;

public sealed class PriceList
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public DateOnly EffectiveDate { get; set; }
    public DateOnly? ExpirationDate { get; set; }
    public string? Description { get; set; }
    public string? Currency { get; set; }
    public List<PriceItem> Items { get; set; } = [];
}
