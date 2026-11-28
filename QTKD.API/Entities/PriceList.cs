namespace QTKD.API.Entities;

public sealed class PriceList
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public DateOnly EffectiveDate { get; set; }
    public List<PriceItem> Items { get; set; } = [];
}
