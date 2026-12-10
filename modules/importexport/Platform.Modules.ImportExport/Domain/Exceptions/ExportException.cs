using System.Net;
using Platform.DDD.Domain.Shared.ExceptionHandling;
using Platform.Modules.ImportExport.Domain.Constants;

namespace Platform.Modules.ImportExport.Domain.Exceptions;

public sealed class ExportException : BusinessException
{
    public override HttpStatusCode HttpStatusCode { get; } = HttpStatusCode.BadRequest;

    public ExportException(string message)
        : base(ImportExportErrorCode.ExportFailed, new ErrorMessageArgs(message))
    {
    }

    public ExportException(string message, Exception innerException)
        : base(ImportExportErrorCode.ExportFailed, new ErrorMessageArgs(message), innerException: innerException)
    {
    }
}
