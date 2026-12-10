using System.Net;
using Platform.DDD.Domain.Shared.ExceptionHandling;
using Platform.Modules.ImportExport.Domain.Constants;

namespace Platform.Modules.ImportExport.Domain.Exceptions;

public sealed class InvalidTemplateException : BusinessException
{
    public override HttpStatusCode HttpStatusCode { get; } = HttpStatusCode.BadRequest;

    public InvalidTemplateException(string message)
        : base(ImportExportErrorCode.InvalidTemplate, new ErrorMessageArgs(message))
    {
    }
}
