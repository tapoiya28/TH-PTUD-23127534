using Microsoft.AspNetCore.Mvc;
using QTKD.API.DTOs;
using QTKD.API.Interfaces;

namespace QTKD.API.Controllers;

[ApiController]
[Route("api/contracts")]
public sealed class ContractsController(IQtkdService service) : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<ContractDto>> GetAll(CancellationToken ct) => service.GetContractsAsync(ct);

    [HttpGet("{id:int}")]
    public Task<ContractDto> GetById(int id, CancellationToken ct) => service.GetContractAsync(id, ct);

    [HttpPost]
    public async Task<ActionResult<ContractDto>> Create(CreateContractDto request, CancellationToken ct)
    {
        var contract = await service.CreateContractAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = contract.Id }, contract);
    }

    [HttpPut("{id:int}/dates")]
    public Task<ContractDto> UpdateDates(int id, UpdateContractDatesDto request, CancellationToken ct) =>
        service.UpdateContractDatesAsync(id, request, ct);

    [HttpPut("{id:int}/details")]
    public Task<ContractDto> UpdateDetails(int id, UpdateContractDetailsDto request, CancellationToken ct) =>
        service.UpdateContractDetailsAsync(id, request, ct);

    [HttpPost("{id:int}/submit")]
    public Task<ContractDto> Submit(int id, CancellationToken ct) => service.SubmitContractAsync(id, ct);
}
