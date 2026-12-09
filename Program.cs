using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace AemEnersolSync;

internal class Program
{
    private const string BaseUrl = "http://test-demo.aemenersol.com/";
    private const string LoginEndpoint = "api/Account/Login"; 
    private const string ActualEndpoint = "api/PlatformWell/GetPlatformWellActual";
    private const string DummyEndpoint = "api/PlatformWell/GetPlatformWellDummy";

    private static async Task Main()
    {
        using var httpClient = new HttpClient { BaseAddress = new Uri(BaseUrl) };
        var jsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };

        string? token = await LoginAsync(httpClient, jsonOptions);
        if (string.IsNullOrWhiteSpace(token))
        {
            Console.WriteLine("Could not extract Bearer token. Check LoginEndpoint and response body.");
            return;
        }

        httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var db = new AppDbContext();
        await db.Database.MigrateAsync();

        Console.WriteLine("Syncing GetPlatformWellActual...");
        await SyncPlatformsAndWellsAsync(httpClient, db, ActualEndpoint, jsonOptions);

        Console.WriteLine("Syncing GetPlatformWellDummy...");
        await SyncPlatformsAndWellsAsync(httpClient, db, DummyEndpoint, jsonOptions);

        Console.WriteLine("Sync completed.");
    }

    private static async Task<string?> LoginAsync(HttpClient httpClient, JsonSerializerOptions jsonOptions)
    {
        var payload = new LoginRequest
        {
            Email = "user@aemenersol.com",
            Username = "user@aemenersol.com",
            Password = "Test@123"
        };

        HttpResponseMessage response = await httpClient.PostAsJsonAsync(LoginEndpoint, payload, jsonOptions);
        response.EnsureSuccessStatusCode();

        string body = await response.Content.ReadAsStringAsync();
        using JsonDocument doc = JsonDocument.Parse(body);

        if (doc.RootElement.ValueKind == JsonValueKind.String)
        {
            return doc.RootElement.GetString();
        }

        if (doc.RootElement.ValueKind == JsonValueKind.Object)
        {
            foreach (string key in new[] { "token", "accessToken", "access_token", "bearerToken" })
            {
                if (doc.RootElement.TryGetProperty(key, out JsonElement prop) && prop.ValueKind == JsonValueKind.String)
                {
                    return prop.GetString();
                }
            }

            if (doc.RootElement.TryGetProperty("data", out JsonElement dataElem) && dataElem.ValueKind == JsonValueKind.Object)
            {
                foreach (string key in new[] { "token", "accessToken", "access_token" })
                {
                    if (dataElem.TryGetProperty(key, out JsonElement prop) && prop.ValueKind == JsonValueKind.String)
                    {
                        return prop.GetString();
                    }
                }
            }
        }

        return null;
    }

    private static async Task SyncPlatformsAndWellsAsync(
        HttpClient httpClient,
        AppDbContext db,
        string endpoint,
        JsonSerializerOptions jsonOptions)
    {
        HttpResponseMessage response = await httpClient.GetAsync(endpoint);
        response.EnsureSuccessStatusCode();

        List<PlatformDto>? platforms = await response.Content.ReadFromJsonAsync<List<PlatformDto>>(jsonOptions);
        if (platforms is null) return;

        foreach (PlatformDto pDto in platforms)
        {
            if (!pDto.Id.HasValue) continue;

            int platformId = pDto.Id.Value;
            Platform? existingPlatform = await db.Platforms.FirstOrDefaultAsync(p => p.Id == platformId);

            if (existingPlatform is null)
            {
                db.Platforms.Add(new Platform
                {
                    Id = platformId,
                    PlatformName = pDto.UniqueName,
                    Latitude = pDto.Latitude,
                    Longitude = pDto.Longitude,
                    CreatedAt = pDto.CreatedAt,
                    UpdatedAt = pDto.UpdatedAt
                });
            }
            else
            {
                if (pDto.UniqueName is not null) existingPlatform.PlatformName = pDto.UniqueName;
                if (pDto.Latitude.HasValue) existingPlatform.Latitude = pDto.Latitude.Value;
                if (pDto.Longitude.HasValue) existingPlatform.Longitude = pDto.Longitude.Value;
                if (pDto.CreatedAt.HasValue) existingPlatform.CreatedAt = pDto.CreatedAt.Value;
                if (pDto.UpdatedAt.HasValue) existingPlatform.UpdatedAt = pDto.UpdatedAt.Value;
            }

            if (pDto.Well is not null)
            {
                foreach (WellDto wDto in pDto.Well)
                {
                    if (!wDto.Id.HasValue) continue;

                    int wellId = wDto.Id.Value;
                    int resolvedPlatformId = wDto.PlatformId ?? platformId;
                    Well? existingWell = await db.Wells.FirstOrDefaultAsync(w => w.Id == wellId);

                    if (existingWell is null)
                    {
                        db.Wells.Add(new Well
                        {
                            Id = wellId,
                            PlatformId = resolvedPlatformId,
                            UniqueName = wDto.UniqueName,
                            Latitude = wDto.Latitude,
                            Longitude = wDto.Longitude,
                            CreatedAt = wDto.CreatedAt,
                            UpdatedAt = wDto.UpdatedAt
                        });
                    }
                    else
                    {
                        if (wDto.PlatformId.HasValue) existingWell.PlatformId = wDto.PlatformId.Value;
                        if (wDto.UniqueName is not null) existingWell.UniqueName = wDto.UniqueName;
                        if (wDto.Latitude.HasValue) existingWell.Latitude = wDto.Latitude.Value;
                        if (wDto.Longitude.HasValue) existingWell.Longitude = wDto.Longitude.Value;
                        if (wDto.CreatedAt.HasValue) existingWell.CreatedAt = wDto.CreatedAt.Value;
                        if (wDto.UpdatedAt.HasValue) existingWell.UpdatedAt = wDto.UpdatedAt.Value;
                    }
                }
            }
        }

        await db.SaveChangesAsync();
    }
}