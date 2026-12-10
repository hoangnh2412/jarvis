using Asp.Versioning;
using Platform.DDD.Domain.Repositories;
using Platform.DDD.Domain.Shared.Extensions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sample.Entities;
using Sample.Persistence;
using Platform.Authentication.Realms;

namespace Sample.Controllers;

[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/storage")]
[ApiController]
public class StorageController(ISampleTenantUnitOfWork uow) : AppApiControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAsync(CancellationToken cancellationToken)
    {
        var repo = await uow.GetRepositoryAsync<IRepository<Student>>(cancellationToken).ConfigureAwait(false);
        var items = await repo.GetQuery().ToListAsync(cancellationToken).ConfigureAwait(false);
        return Ok(items);
    }

    [HttpPost]
    public async Task<IActionResult> CreateAsync(
        [FromBody] Student student,
        CancellationToken cancellationToken)
    {
        var repo = await uow.GetRepositoryAsync<IRepository<Student>>(cancellationToken).ConfigureAwait(false);
        await repo.InsertAsync(new Student
        {
            Id = Guid.NewGuid(),
            Name = StringExtension.GenerateRandom(10, true, true, true, true),
            Age = Random.Shared.Next(1, 100),
        }, cancellationToken);
        await uow.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Ok();
    }
}