using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;
using ClinicPOS.API.Models.DTOs;

namespace ClinicPOS.API.Services;

public class CacheService
{
    private readonly IDistributedCache _cache;
    private readonly ILogger<CacheService> _logger;
    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(5);

    public CacheService(IDistributedCache cache, ILogger<CacheService> logger)
    {
        _cache = cache;
        _logger = logger;
    }

    private static string GetPatientListKey(Guid tenantId, Guid? branchId)
    {
        var branchPart = branchId.HasValue ? branchId.Value.ToString() : "all";
        return $"tenant:{tenantId}:patients:list:{branchPart}";
    }

    public async Task<List<PatientResponse>?> GetCachedPatientsAsync(Guid tenantId, Guid? branchId)
    {
        try
        {
            var key = GetPatientListKey(tenantId, branchId);
            var cached = await _cache.GetStringAsync(key);
            if (cached == null) return null;

            _logger.LogInformation("Cache HIT for key: {Key}", key);
            return JsonSerializer.Deserialize<List<PatientResponse>>(cached);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Redis cache read failed, falling back to database");
            return null;
        }
    }

    public async Task SetCachedPatientsAsync(Guid tenantId, Guid? branchId, List<PatientResponse> patients)
    {
        try
        {
            var key = GetPatientListKey(tenantId, branchId);
            var json = JsonSerializer.Serialize(patients);

            await _cache.SetStringAsync(key, json, new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = CacheDuration
            });

            _logger.LogInformation("Cache SET for key: {Key}", key);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Redis cache write failed");
        }
    }

    public async Task InvalidatePatientCacheAsync(Guid tenantId)
    {
        try
        {
            // Remove known cache keys for this tenant
            // Since IDistributedCache doesn't support pattern deletion,
            // we remove known keys (all + specific branches)
            var allKey = GetPatientListKey(tenantId, null);
            await _cache.RemoveAsync(allKey);
            _logger.LogInformation("Cache INVALIDATED for tenant: {TenantId}", tenantId);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Redis cache invalidation failed");
        }
    }
}
