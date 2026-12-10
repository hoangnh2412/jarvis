using System.Net;
using Platform.DDD.Domain.Shared.ExceptionHandling;
using Platform.Modules.ImportExport.Domain.Constants;

namespace Platform.Modules.ImportExport.Domain.Exceptions;

public sealed class FileTooLargeException : BusinessException
{
    public override HttpStatusCode HttpStatusCode { get; } = HttpStatusCode.BadRequest;

    public FileTooLargeException(long actualSize, long maxSize)
        : base(ImportExportErrorCode.FileTooLarge, new ErrorMessageArgs(actualSize, maxSize))
    {
    }
}
