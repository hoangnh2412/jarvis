using System.Net;
using Platform.DDD.Domain.Shared.ExceptionHandling;
using Platform.Modules.ImportExport.Domain.Constants;

namespace Platform.Modules.ImportExport.Domain.Exceptions;

public sealed class ExcelParsingException : BusinessException
{
    public override HttpStatusCode HttpStatusCode { get; } = HttpStatusCode.BadRequest;

    public ExcelParsingException(string message)
        : base(ImportExportErrorCode.ExcelParsingFailed, new ErrorMessageArgs(message))
    {
    }

    public ExcelParsingException(string message, Exception innerException)
        : base(ImportExportErrorCode.ExcelParsingFailed, new ErrorMessageArgs(message), innerException: innerException)
    {
    }
}
