using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ClinicPOS.API.Data;

namespace ClinicPOS.Tests;

public class PatientTenantScopeTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public PatientTenantScopeTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                // Remove the real DbContext registration
                var descriptor = services.SingleOrDefault(d =>
                    d.ServiceType == typeof(DbContextOptions<ClinicDbContext>));
                if (descriptor != null) services.Remove(descriptor);

                // Add InMemory database for tests
                services.AddDbContext<ClinicDbContext>((sp, options) =>
                {
                    options.UseInMemoryDatabase("TestDb_TenantScope_" + Guid.NewGuid());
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
    public async Task Patient_From_TenantA_Is_Not_Visible_To_TenantB()
    {
        var client = _factory.CreateClient();

        // Login as Tenant 1 admin
        var token1 = await GetTokenAsync(client, "admin", "admin123");

        // Login as Tenant 2 admin
        var token2 = await GetTokenAsync(client, "admin2", "admin123");

        // Create patient in Tenant 1
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token1);
        var createResponse = await client.PostAsJsonAsync("/api/patients", new
        {
            firstName = "Test",
            lastName = "Patient",
            phoneNumber = "0999999999"
        });
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        // List patients as Tenant 1 — should see the patient
        var list1Response = await client.GetFromJsonAsync<JsonElement>("/api/patients");
        var tenant1Patients = list1Response.EnumerateArray().ToList();
        Assert.Contains(tenant1Patients, p => p.GetProperty("phoneNumber").GetString() == "0999999999");

        // List patients as Tenant 2 — should NOT see Tenant 1's patient
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token2);
        var list2Response = await client.GetFromJsonAsync<JsonElement>("/api/patients");
        var tenant2Patients = list2Response.EnumerateArray().ToList();
        Assert.DoesNotContain(tenant2Patients, p => p.GetProperty("phoneNumber").GetString() == "0999999999");
    }
}
