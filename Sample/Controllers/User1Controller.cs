using System.Diagnostics;
using Asp.Versioning;
using Platform.DDD.Domain.Shared.Enums;
using Microsoft.AspNetCore.Mvc;
using Sample.ErrorCodes;
using Sample.Models;
using Sample.Persistence;
using Sample.Services;
using Sample.Swagger;
using Sample.Telemetry;
using StackExchange.Redis;
using Swashbuckle.AspNetCore.Filters;
using Platform.Authentication.Realms;

namespace Sample.Controllers;

[ApiVersion(ApiVersions.Current)]
[ApiController]
[Route("api/v{version:apiVersion}/users")]
public class User1Controller(
    ILogger<User1Controller> logger,
    ISampleTenantUnitOfWork unitOfWork,
    [FromKeyedServices("Default")] IConnectionMultiplexer redis) : AppApiControllerBase
{
    /// <summary>Must match <c>AddSource("Sample")</c> in Platform OpenTelemetry defaults.</summary>
    private static readonly ActivitySource ActivitySource = new("Sample", "1.0.0");

    /// <summary>Demo aggregate of PostgreSQL student count and Redis hit counter (v1).</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>After <c>ApiResponseWrapperMiddleware</c>, JSON is <c>BaseResponse&lt;<see cref="UserV1GetData"/>&gt;</c> with this payload in <c>data</c>.</returns>
    [ApiVersion("1.0")]
    [HttpGet]
    [SwaggerResponseExample(200, typeof(UserV1GetResponseExampleProvider))]
    public async Task<ActionResult<UserV1GetData>> GetV1(CancellationToken cancellationToken)
    {
        using var activity = ActivitySource.StartActivity("Sample.Users.V1.Get");
        activity?.SetTag("sample.feature", "manual-span");

        var sw = Stopwatch.StartNew();
        var (studentCount, dbOk) = await SampleUserV1Probe.CountStudentsAsync(unitOfWork, logger, cancellationToken).ConfigureAwait(false);
        var (redisHits, redisOk) = await SampleUserV1Probe.IncrementRedisHitsAsync(redis, logger).ConfigureAwait(false);
        sw.Stop();
        SampleUserV1Metrics.HandlerDurationSeconds.Record(sw.Elapsed.TotalSeconds);

        logger.LogInformation(
            "Demo Users v1: students={StudentCount}, redisHits={RedisHits}, dbOk={DbOk}, redisOk={RedisOk}",
            studentCount,
            redisHits,
            dbOk,
            redisOk);

        return Ok(new UserV1GetData
        {
            Data = "User API v1",
            StudentCount = studentCount,
            DbQuerySucceeded = dbOk,
            RedisHits = redisHits,
            RedisSucceeded = redisOk
        });
    }

    /// <summary>
    /// Demo HTTP 422: <c>BusinessException</c> + <see cref="SampleErrorCode"/>. Client đọc <b>code</b> trong JSON (ví dụ <c>Sample:10002</c>).
    /// </summary>
    [ApiVersion("1.0")]
    [HttpGet("demo-422/stale-write")]
    [SwaggerResponseExample(422, typeof(UserV1422ResponseExampleProvider))]
    public IActionResult Demo422StaleWrite()
    {
        SampleDemoScenarios.StaleWrite();
        return Ok();
    }

    /// <summary>
    /// Demo HTTP 422: mã <see cref="BaseErrorCode"/> — <c>code</c> trả về dạng <c>Sample:&lt;suffix&gt;</c> (ví dụ captcha).
    /// </summary>
    [ApiVersion("1.0")]
    [HttpGet("demo-422/captcha")]
    [SwaggerResponseExample(422, typeof(UserV1422ResponseExampleProvider))]
    public IActionResult Demo422CaptchaRequired()
    {
        SampleDemoScenarios.CaptchaRequired();
        return Ok();
    }

    /// <summary>
    /// Demo HTTP 422: vẫn có <c>code</c>; thêm <c>data</c> khi exception có <c>Content</c> (<c>BaseResponse&lt;object&gt;</c>).
    /// </summary>
    [ApiVersion("1.0")]
    [HttpGet("demo-422/with-content")]
    [SwaggerResponseExample(422, typeof(UserV1422WithDataResponseExampleProvider))]
    public IActionResult Demo422WithContent()
    {
        SampleDemoScenarios.WithContent();
        return Ok();
    }

    /// <summary>
    /// Demo HTTP 422: hai nhánh <c>throw</c> (ở <see cref="SampleDemoScenarios"/>) với mã khác nhau — mỗi response vẫn có <c>code</c> rõ ràng (<c>branch=a</c> → <c>Sample:10003</c>, <c>b</c> → <c>Sample:10004</c>).
    /// </summary>
    /// <param name="branch"><c>a</c> hoặc <c>b</c> để đổi mã lỗi trong cùng endpoint.</param>
    [ApiVersion("1.0")]
    [HttpGet("demo-422/two-throw-sites")]
    [SwaggerResponseExample(422, typeof(UserV1422ResponseExampleProvider))]
    public IActionResult Demo422TwoThrowSites([FromQuery] string branch = "a")
    {
        SampleDemoScenarios.TwoThrowSites(branch);
        return Ok();
    }
}
