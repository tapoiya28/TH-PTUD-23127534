using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using QTKD.API.Data;
using QTKD.API.Interfaces;
using QTKD.API.Repositories;
using QTKD.API.Services;

var builder = WebApplication.CreateBuilder(args);
var connection = builder.Configuration.GetConnectionString("Qtkd")
    ?? throw new InvalidOperationException("Configure ConnectionStrings:Qtkd before starting QTKD.");

builder.Services.AddDbContext<QtkdDbContext>(options => options.UseNpgsql(connection));
builder.Services.AddScoped<IQtkdRepository, QtkdRepository>();
builder.Services.AddScoped<IQtkdService, QtkdService>();
builder.Services.AddControllers().AddJsonOptions(options =>
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddProblemDetails();

var app = builder.Build();
app.UseExceptionHandler();
app.UseMiddleware<QTKD.API.Middleware.BusinessExceptionMiddleware>();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
app.MapControllers();
app.Run();
