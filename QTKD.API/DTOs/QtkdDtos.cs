using System.ComponentModel.DataAnnotations;
using QTKD.API.Entities;

namespace QTKD.API.DTOs;

public sealed record CreateCustomerDto([Required, MaxLength(200)] string Name,
    [MaxLength(30)] string? TaxCode = null, [EmailAddress, MaxLength(254)] string? Email = null,
    [MaxLength(30)] string? Phone = null, [MaxLength(500)] string? Address = null);
public sealed record CustomerDto(int Id, string Name, CustomerStatus Status,
    string? TaxCode, string? Email, string? Phone, string? Address);

public sealed record CreateContractDto(
    [Required, MaxLength(40)] string ContractNo, int CustomerId, DateOnly? StartDate, DateOnly? EndDate,
    [MaxLength(200)] string? Title = null, [MaxLength(2000)] string? Description = null,
    decimal? TotalValue = null, string? Currency = null);
public sealed record UpdateContractDetailsDto(
    [MaxLength(200)] string? Title, [MaxLength(2000)] string? Description,
    decimal? TotalValue, string? Currency);
public sealed record UpdateContractDatesDto(DateOnly? StartDate, DateOnly? EndDate);
public sealed record ContractDto(int Id, string ContractNo, int CustomerId, DateOnly? StartDate,
    DateOnly? EndDate, ContractStatus Status, DateTimeOffset? SubmittedAt,
    string? Title, string? Description, decimal? TotalValue, string? Currency, CustomerDto Customer);

public sealed record PriceListDto(int Id, string Name, DateOnly EffectiveDate,
    DateOnly? ExpirationDate, string? Description, string? Currency, IReadOnlyList<PriceItemDto> Items);
public sealed record PriceItemDto(string ServiceCode, decimal UnitPrice,
    string? ServiceName, string? Unit, string? Description);
