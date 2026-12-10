using Platform.DDD.Domain.Repositories;
using Platform.DDD.Domain.Services;
using Platform.Modules.ImportExport.Application.Import;
using Platform.Modules.ImportExport.Application.Import.Models;
using Platform.Modules.ImportExport.Domain.Models;
using Platform.Multitenancy;
using Sample.Entities;
using Sample.ImportExport.Constants;
using Sample.Persistence;

namespace Sample.ImportExport.Services;

/// <summary>
/// Demo persister: binds import rows (Name / Age) vào <see cref="Student"/> qua DictionaryPropertyBinder.
/// </summary>
public sealed class StudentImportModulePersister(
    ISampleTenantUnitOfWork unitOfWork,
    ICurrentTenant<CurrentTenantInfo> currentTenant) : IImportModulePersister
{
    private static readonly HashSet<string> BindWhitelist =
        new(StringComparer.OrdinalIgnoreCase) { "Name", "Age" };

    public string EntityKey => ImportExportEntityKeys.Student;

    public async Task<ImportPersistResult> SaveAsync(
        IReadOnlyList<IReadOnlyDictionary<string, object?>> rows,
        TemplateDefinition template,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await RequireTenantIdAsync(cancellationToken).ConfigureAwait(false);

        var repo = await unitOfWork.GetRepositoryAsync<IRepository<Student>>(cancellationToken).ConfigureAwait(false);
        var entities = new List<Student>(rows.Count);
        var errors = new List<ImportRowError>();

        for (var i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            try
            {
                var student = new Student
                {
                    Id = Guid.NewGuid(),
                    Name = string.Empty,
                    TenantId = tenantId,
                };
                DictionaryPropertyBinder.Bind(student, row, BindWhitelist);
                if (string.IsNullOrWhiteSpace(student.Name))
                    throw new InvalidOperationException("Name is required.");

                student.Name = student.Name.Trim();
                entities.Add(student);
            }
            catch (Exception ex)
            {
                errors.Add(new ImportRowError(
                    RowNumber: i + 1,
                    Message: ex.Message,
                    ErrorCode: ImportErrorCodes.PersistFailed,
                    SheetName: template.SheetName));
            }
        }

        foreach (var entity in entities)
            await repo.InsertAsync(entity, cancellationToken).ConfigureAwait(false);

        if (entities.Count > 0)
            await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return new ImportPersistResult
        {
            SavedCount = entities.Count,
            Errors = errors
        };
    }

    private async Task<Guid> RequireTenantIdAsync(CancellationToken cancellationToken)
    {
        var tenantId = await currentTenant.GetIdAsync(cancellationToken).ConfigureAwait(false);
        if (tenantId is null || tenantId == Guid.Empty)
            throw new InvalidOperationException("TenantId is required to persist students.");

        return tenantId.Value;
    }
}
