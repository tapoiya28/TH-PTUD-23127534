using Microsoft.AspNetCore.Mvc;
using QTKD.API.DTOs;
using QTKD.API.Interfaces;

namespace QTKD.API.Controllers;

[ApiController]
[Route("api/price-lists")]
public sealed class PriceListsController(IQtkdService service) : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<PriceListDto>> GetAll(CancellationToken ct) => service.GetPriceListsAsync(ct);

    [HttpGet("{id:int}")]
    public Task<PriceListDto> GetById(int id, CancellationToken ct) => service.GetPriceListAsync(id, ct);

    [HttpPost]
    public async Task<ActionResult<PriceListDto>> Create(CreatePriceListDto request, CancellationToken ct)
    {
        var list = await service.CreatePriceListAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = list.Id }, list);
    }

    [HttpGet("{id:int}/items")]
    public Task<IReadOnlyList<PriceItemDto>> GetItems(int id, CancellationToken ct) =>
        service.GetPriceItemsAsync(id, ct);

    [HttpGet("{id:int}/items/{serviceCode}")]
    public Task<PriceItemDto> GetItem(int id, string serviceCode, CancellationToken ct) =>
        service.GetPriceItemAsync(id, serviceCode, ct);

    [HttpPost("{id:int}/items")]
    public async Task<ActionResult<PriceItemDto>> CreateItem(int id, CreatePriceItemDto request, CancellationToken ct)
    {
        var item = await service.CreatePriceItemAsync(id, request, ct);
        return CreatedAtAction(nameof(GetItem), new { id, serviceCode = item.ServiceCode }, item);
    }
}
