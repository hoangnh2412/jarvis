using Platform.Tenants.Authorization;
using Microsoft.AspNetCore.Authorization;
using Asp.Versioning;
using Dapper;
using Microsoft.AspNetCore.Mvc;
using Platform.ORM.Dapper;
using Sample.Entities;
using Sample.Services;
using Platform.Authentication.Realms;

namespace Sample.Controllers;

/// <summary>
/// Sample CRUD against Master <c>Tenant</c> via <c>Platform.ORM.Dapper</c> (<see cref="ISqlConnectionFactory"/>).
/// </summary>
[ApiController]
// Demo ORM thao tác bảng tenant trên Master ⇒ chỉ site Platform (ADR 2026-11-19 realm-scope-lock D1, D3).
[Route("api/v{version:apiVersion}/platform/demo/orm/dapper/tenants")]
[Authorize(Policy = PlatformTenantPermissions.Manage)]
[ApiVersion("1.0")]
public class DapperController(ISqlConnectionFactory connections) : PlatformApiControllerBase
{
    [HttpGet]
    public async Task<IActionResult> ListAsync(CancellationToken cancellationToken)
    {
        await using var connection = await connections.OpenDbConnectionAsync(cancellationToken).ConfigureAwait(false);
        var items = await connection.QueryAsync<Tenant>(new CommandDefinition(
            """
            SELECT "Id", "ConnectionString"
            FROM "Tenant"
            ORDER BY "Id"
            """,
            cancellationToken: cancellationToken)).ConfigureAwait(false);

        return Ok(items);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        await using var connection = await connections.OpenDbConnectionAsync(cancellationToken).ConfigureAwait(false);
        var item = await connection.QuerySingleOrDefaultAsync<Tenant>(new CommandDefinition(
            """
            SELECT "Id", "ConnectionString"
            FROM "Tenant"
            WHERE "Id" = @Id
            """,
            new { Id = id },
            cancellationToken: cancellationToken)).ConfigureAwait(false);

        return Ok(SampleRequestGuard.RequireFound(item));
    }

    [HttpPost]
    public async Task<IActionResult> CreateAsync(
        [FromBody] TenantWriteRequest request,
        CancellationToken cancellationToken)
    {
        var tenant = new Tenant
        {
            Id = request.Id ?? Guid.NewGuid(),
            ConnectionString = SampleRequestGuard.RequireConnectionString(request.ConnectionString)
        };

        await using var connection = await connections.OpenDbConnectionAsync(cancellationToken).ConfigureAwait(false);
        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO "Tenant" ("Id", "ConnectionString")
            VALUES (@Id, @ConnectionString)
            """,
            tenant,
            cancellationToken: cancellationToken)).ConfigureAwait(false);

        return CreatedAtAction(nameof(GetByIdAsync), new { id = tenant.Id, version = "1.0" }, tenant);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateAsync(
        Guid id,
        [FromBody] TenantWriteRequest request,
        CancellationToken cancellationToken)
    {
        var connectionString = SampleRequestGuard.RequireConnectionString(request.ConnectionString);

        await using var connection = await connections.OpenDbConnectionAsync(cancellationToken).ConfigureAwait(false);
        var affected = await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE "Tenant"
            SET "ConnectionString" = @ConnectionString
            WHERE "Id" = @Id
            """,
            new { Id = id, ConnectionString = connectionString },
            cancellationToken: cancellationToken)).ConfigureAwait(false);

        SampleRequestGuard.RequireAffected(affected);

        return Ok(new Tenant { Id = id, ConnectionString = connectionString });
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        await using var connection = await connections.OpenDbConnectionAsync(cancellationToken).ConfigureAwait(false);
        var affected = await connection.ExecuteAsync(new CommandDefinition(
            """
            DELETE FROM "Tenant"
            WHERE "Id" = @Id
            """,
            new { Id = id },
            cancellationToken: cancellationToken)).ConfigureAwait(false);

        SampleRequestGuard.RequireAffected(affected);
        return NoContent();
    }
}

public sealed record TenantWriteRequest(string ConnectionString, Guid? Id = null);
