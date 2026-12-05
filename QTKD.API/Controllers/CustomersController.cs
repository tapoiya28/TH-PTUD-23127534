using Microsoft.AspNetCore.Mvc;
using QTKD.API.DTOs;
using QTKD.API.Interfaces;

namespace QTKD.API.Controllers;

[ApiController]
[Route("api/customers")]
public sealed class CustomersController(IQtkdService service) : ControllerBase
{
    [HttpPut("{id:int}")]
    public Task<CustomerDto> Update(int id, CreateCustomerDto request, CancellationToken ct) =>
        service.UpdateCustomerAsync(id, request, ct);

    [HttpGet]
    public Task<IReadOnlyList<CustomerDto>> GetAll(CancellationToken ct) => service.GetCustomersAsync(ct);

    [HttpGet("{id:int}")]
    public Task<CustomerDto> GetById(int id, CancellationToken ct) => service.GetCustomerAsync(id, ct);

    [HttpPost]
    public async Task<ActionResult<CustomerDto>> Create(CreateCustomerDto request, CancellationToken ct)
    {
        var customer = await service.CreateCustomerAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = customer.Id }, customer);
    }
}
