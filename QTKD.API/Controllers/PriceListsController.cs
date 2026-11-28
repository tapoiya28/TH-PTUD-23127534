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
}
