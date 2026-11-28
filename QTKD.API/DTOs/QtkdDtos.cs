using System.ComponentModel.DataAnnotations;
using QTKD.API.Entities;

namespace QTKD.API.DTOs;

public sealed record CreateCustomerDto([Required, MaxLength(200)] string Name);
public sealed record CustomerDto(int Id, string Name, CustomerStatus Status);

public sealed record CreateContractDto(
    [Required, MaxLength(40)] string ContractNo, int CustomerId, DateOnly? StartDate, DateOnly? EndDate);
public sealed record UpdateContractDatesDto(DateOnly? StartDate, DateOnly? EndDate);
public sealed record ContractDto(int Id, string ContractNo, int CustomerId, DateOnly? StartDate,
    DateOnly? EndDate, ContractStatus Status, DateTimeOffset? SubmittedAt);

public sealed record PriceListDto(int Id, string Name, DateOnly EffectiveDate, IReadOnlyList<PriceItemDto> Items);
public sealed record PriceItemDto(string ServiceCode, decimal UnitPrice);
