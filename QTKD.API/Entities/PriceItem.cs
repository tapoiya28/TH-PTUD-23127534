namespace QTKD.API.Entities;

public sealed class PriceItem
{
    public int PriceListId { get; set; }
    public required string ServiceCode { get; set; }
    public string? ServiceName { get; set; }
    public string? Unit { get; set; }
    public string? Description { get; set; }
    public decimal UnitPrice { get; set; }
}
