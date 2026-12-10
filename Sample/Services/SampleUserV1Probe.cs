using Microsoft.Extensions.Logging;
using Platform.DDD.Domain.Repositories;
using Sample.Entities;
using Sample.Persistence;
using Sample.Telemetry;
using StackExchange.Redis;

namespace Sample.Services;

/// <summary>
/// Probe demo cho <c>GET /users</c> v1: đếm học sinh (PostgreSQL) và tăng bộ đếm (Redis).
/// Hạ tầng lỗi không làm hỏng response — cờ <c>Succeeded</c> báo kết quả, lỗi ghi log + metric.
/// </summary>
public static class SampleUserV1Probe
{
    private const string RedisHitsKey = "sample:demo:users:v1:hits";

    public static async Task<(int StudentCount, bool Succeeded)> CountStudentsAsync(
        ISampleTenantUnitOfWork unitOfWork,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        try
        {
            var repo = await unitOfWork.GetRepositoryAsync<IRepository<Student>>().ConfigureAwait(false);
            var studentCount = await repo.CountAsync(cancellationToken: cancellationToken).ConfigureAwait(false);
            SampleUserV1Metrics.DbQueries.Add(1, new KeyValuePair<string, object?>("outcome", "success"));
            return (studentCount, true);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Demo DB query failed (ensure PostgreSQL and migrations).");
            SampleUserV1Metrics.DbQueries.Add(1, new KeyValuePair<string, object?>("outcome", "error"));
            return (0, false);
        }
    }

    public static async Task<(long Hits, bool Succeeded)> IncrementRedisHitsAsync(
        IConnectionMultiplexer redis,
        ILogger logger)
    {
        try
        {
            var db = redis.GetDatabase();
            var hits = await db.StringIncrementAsync(RedisHitsKey).ConfigureAwait(false);
            await db.KeyExpireAsync(RedisHitsKey, TimeSpan.FromHours(24)).ConfigureAwait(false);
            SampleUserV1Metrics.RedisOperations.Add(1, new KeyValuePair<string, object?>("op", "incr_hit"));
            return (hits, true);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Demo Redis failed (ensure Redis at Cache:DistributedGroups:Redis:Default:Configuration).");
            SampleUserV1Metrics.RedisOperations.Add(1, new KeyValuePair<string, object?>("op", "error"));
            return (0, false);
        }
    }
}
