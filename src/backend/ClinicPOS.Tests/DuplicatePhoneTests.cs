using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ClinicPOS.API.Data;

namespace ClinicPOS.Tests;

public class DuplicatePhoneTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public DuplicatePhoneTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                var descriptor = services.SingleOrDefault(d =>
                    d.ServiceType == typeof(DbContextOptions<ClinicDbContext>));
                if (descriptor != null) services.Remove(descriptor);

                services.AddDbContext<ClinicDbContext>((sp, options) =>
                {
                    options.UseInMemoryDatabase("TestDb_DuplicatePhone_" + Guid.NewGuid());
                });
            });
        });
    }

    private async Task<string> GetTokenAsync(HttpClient client, string username, string password)
    {
        var response = await client.PostAsJsonAsync("/api/auth/login", new { username, password });
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        return json.GetProperty("token").GetString()!;
    }

    [Fact]
    public async Task Duplicate_Phone_In_Same_Tenant_Returns_409()
    {
        var client = _factory.CreateClient();
        var token = await GetTokenAsync(client, "admin", "admin123");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        const string phone = "0888888888";

        // First create — should succeed
        var response1 = await client.PostAsJsonAsync("/api/patients", new
        {
            firstName = "First",
            lastName = "Patient",
            phoneNumber = phone
        });
        Assert.Equal(HttpStatusCode.Created, response1.StatusCode);

        // Second create with same phone in same tenant — should fail
        var response2 = await client.PostAsJsonAsync("/api/patients", new
        {
            firstName = "Second",
            lastName = "Patient",
            phoneNumber = phone
        });
        Assert.Equal(HttpStatusCode.Conflict, response2.StatusCode);

        var error = await response2.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("DUPLICATE_PHONE", error.GetProperty("error").GetString());
    }

    [Fact]
    public async Task Same_Phone_In_Different_Tenant_Is_Allowed()
    {
        var client = _factory.CreateClient();
        const string phone = "0777777777";

        // Create in Tenant 1
        var token1 = await GetTokenAsync(client, "admin", "admin123");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token1);
        var response1 = await client.PostAsJsonAsync("/api/patients", new
        {
            firstName = "Tenant1",
            lastName = "Patient",
            phoneNumber = phone
        });
        Assert.Equal(HttpStatusCode.Created, response1.StatusCode);

        // Create (same phone) in Tenant 2 — should succeed
        var token2 = await GetTokenAsync(client, "admin2", "admin123");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token2);
        var response2 = await client.PostAsJsonAsync("/api/patients", new
        {
            firstName = "Tenant2",
            lastName = "Patient",
            phoneNumber = phone
        });
        Assert.Equal(HttpStatusCode.Created, response2.StatusCode);
    }
}
