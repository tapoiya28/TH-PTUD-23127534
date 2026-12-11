using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using QTKD.API.Data;

namespace QTKD.Tests.Integration;

public sealed class PostgresApiFixture : IAsyncLifetime
{
    private readonly string database = $"qtkd_test_{Guid.NewGuid():N}";
    private string? maintenanceConnection;
    private TestApiFactory? factory;
    private bool created;

    public HttpClient Client { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        var configured = Environment.GetEnvironmentVariable("QTKD_TEST_POSTGRES");
        if (string.IsNullOrWhiteSpace(configured))
            throw new InvalidOperationException("Set QTKD_TEST_POSTGRES to a dedicated test PostgreSQL server with CREATEDB access.");

        var connection = new NpgsqlConnectionStringBuilder(configured) { Pooling = false };
        maintenanceConnection = connection.ConnectionString;
        await ExecuteAdminAsync($"CREATE DATABASE \"{database}\"");
        created = true;

        try
        {
            connection.Database = database;
            factory = new TestApiFactory(connection.ConnectionString);
            await WithDatabaseAsync(async db =>
            {
                var databaseInUse = db.Database.GetDbConnection().Database;
                if (databaseInUse != database)
                    throw new InvalidOperationException("The test API is not connected to its isolated database.");
                await db.Database.MigrateAsync();
                return true;
            });
            Client = factory.CreateClient();
        }
        catch
        {
            await DisposeAsync();
            throw;
        }
    }

    public async Task<T> WithDatabaseAsync<T>(Func<QtkdDbContext, Task<T>> operation)
    {
        await using var scope = factory!.Services.CreateAsyncScope();
        return await operation(scope.ServiceProvider.GetRequiredService<QtkdDbContext>());
    }

    public async Task DisposeAsync()
    {
        Client?.Dispose();
        if (factory is not null)
        {
            await factory.DisposeAsync();
            factory = null;
        }

        if (created)
        {
            await ExecuteAdminAsync($"DROP DATABASE \"{database}\"");
            created = false;
        }
    }

    private async Task ExecuteAdminAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(maintenanceConnection);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    private sealed class TestApiFactory(string connectionString) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(
                new Dictionary<string, string?> { ["ConnectionStrings:Qtkd"] = connectionString }));
        }
    }
}
