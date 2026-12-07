
using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using CELD.Api.Data;

internal sealed class SqlServerApiTestContext : IAsyncDisposable
{
    private const string RequiredDatabaseName = "CELD_IntegrationTests";

    private readonly string connectionString;

    private SqlServerApiTestContext(string connectionString)
    {
        this.connectionString = connectionString;
    }

    public WebApplicationFactory<Program> Factory { get; private set; } = null!;

    public string Student1Password { get; } = CreateTestPassword();
    public string Student2Password { get; } = CreateTestPassword();
    public string StaffPassword { get; } = CreateTestPassword();

    public static async Task<SqlServerApiTestContext> CreateAsync()
    {
        var connectionString =
            Environment.GetEnvironmentVariable("CELD_SQLSERVER_TEST_CONNECTION");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Set CELD_SQLSERVER_TEST_CONNECTION before running SQL Server integration tests.");
        }

        ValidateConnectionString(connectionString);

        var context = new SqlServerApiTestContext(connectionString);
        context.Factory = context.CreateFactory();

        await using var scope = context.Factory.Services.CreateAsyncScope();

        var db = scope.ServiceProvider.GetRequiredService<CeldDbContext>();

        if (!await db.Database.CanConnectAsync())
        {
            throw new InvalidOperationException(
                "Could not connect to the SQL Server integration test database.");
        }

        return context;
    }

    private static void ValidateConnectionString(string connectionString)
    {
        var connectionBuilder =
            new SqlConnectionStringBuilder(connectionString);

        if (!string.Equals(
                connectionBuilder.InitialCatalog,
                RequiredDatabaseName,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"SQL Server integration tests must use the {RequiredDatabaseName} database.");
        }
    }

    public HttpClient CreateClient() =>
        Factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("http://localhost"),
            HandleCookies = true,
            AllowAutoRedirect = false
        });

    public async Task<HttpClient> SignInAsAsync(
        string username,
        string password)
    {
        var client = CreateClient();

        var response = await PostWithCsrfAsync(
            client,
            "/api/auth/login",
            new { username, password });

        if (response.StatusCode != HttpStatusCode.OK)
        {
            var detail = await response.Content.ReadAsStringAsync();
            client.Dispose();

            throw new InvalidOperationException(
                $"Test sign-in failed: {detail}");
        }

        response.Dispose();
        return client;
    }

    public async Task<HttpResponseMessage> PostWithCsrfAsync(
        HttpClient client,
        string path,
        object? body = null)
    {
        var token = await client.GetFromJsonAsync<CsrfToken>(
            "/api/auth/csrf")
            ?? throw new InvalidOperationException(
                "The test CSRF endpoint returned no token.");

        using var request = new HttpRequestMessage(HttpMethod.Post, path);

        request.Headers.Add("X-CSRF-TOKEN", token.RequestToken);

        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        return await client.SendAsync(request);
    }

    public async Task ClearReservationDataAsync()
    {
        await using var scope = Factory.Services.CreateAsyncScope();

        var db = scope.ServiceProvider.GetRequiredService<CeldDbContext>();

        await db.HistoryEvents.ExecuteDeleteAsync();
        await db.Reservations.ExecuteDeleteAsync();
    }

    public async Task InstallHistoryFailureTriggerAsync()
    {
        await using var scope = Factory.Services.CreateAsyncScope();

        var db = scope.ServiceProvider.GetRequiredService<CeldDbContext>();

        await db.Database.ExecuteSqlRawAsync(
            """
            CREATE OR ALTER TRIGGER dbo.FailHistoryInsert
            ON dbo.HistoryEvents
            AFTER INSERT
            AS
            BEGIN
                SET NOCOUNT ON;
                THROW 51000, 'Forced history persistence failure', 1;
            END;
            """);
    }

    public async Task DropHistoryFailureTriggerAsync()
    {
        await using var scope = Factory.Services.CreateAsyncScope();

        var db = scope.ServiceProvider.GetRequiredService<CeldDbContext>();

        await db.Database.ExecuteSqlRawAsync(
            "DROP TRIGGER IF EXISTS dbo.FailHistoryInsert;");
    }

    private WebApplicationFactory<Program> CreateFactory() =>
        new SqlServerApiFactory(
            connectionString,
            Student1Password,
            Student2Password,
            StaffPassword);

    private static string CreateTestPassword() =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(24)) + "aA1!";

    public async ValueTask DisposeAsync()
    {
        await Factory.DisposeAsync();
    }

    private sealed record CsrfToken(string RequestToken);

    private sealed class SqlServerApiFactory(
        string databaseConnectionString,
        string student1Password,
        string student2Password,
        string staffPassword)
        : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("SqlServerTesting");

            builder.ConfigureLogging(logging =>
            {
                logging.ClearProviders();
                logging.SetMinimumLevel(LogLevel.Warning);
            });

            builder.ConfigureAppConfiguration((_, configuration) =>
            {
                configuration.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:Celd"] = databaseConnectionString,
                    ["CELD_SEED_STUDENT1_PASSWORD"] = student1Password,
                    ["CELD_SEED_STUDENT2_PASSWORD"] = student2Password,
                    ["CELD_SEED_STAFF_PASSWORD"] = staffPassword
                });
            });
        }
    }
}
