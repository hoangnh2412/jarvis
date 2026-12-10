using Microsoft.EntityFrameworkCore;
using Platform.Host.Entities;
using Platform.OrgStructure;
using Platform.OrgStructure.EntityFramework.Extensions;
using Platform.OrgStructure.EntityFramework.Persistence;

namespace UnitTest.OrgStructureCatalog;

/// <summary>InMemory DbContext cho OrgStructure integration tests.</summary>
internal sealed class OrgStructureTestDbContext : DbContext
{
    public OrgStructureTestDbContext(DbContextOptions options) : base(options) { }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyPlatformOrgStructure<OrgUnit, LegalEntity>();
        modelBuilder.ApplyPlatformOrgMember<OrgUnitMember>();
    }
}

/// <summary>Wrapper trả DbContext cho IOrgStructureDbContextProvider.</summary>
internal sealed class OrgStructureTestContext : IOrgStructureDbContextProvider, IAsyncDisposable
{
    public OrgStructureTestContext(OrgStructureTestDbContext db)
    {
        Db = db;
        db.Database.EnsureCreated();
    }

    public OrgStructureTestDbContext Db { get; }

    DbContext IOrgStructureDbContextProvider.DbContext => Db;

    public ValueTask DisposeAsync() => Db.DisposeAsync();
}