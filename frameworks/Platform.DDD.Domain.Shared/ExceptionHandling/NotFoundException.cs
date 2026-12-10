using System.Net;

namespace Platform.DDD.Domain.Shared.ExceptionHandling;

/// <summary>
/// The class representing exceptions not found the resource. <br />
/// The request will return HttpStatusCode = 404 (NotFound) <br />
/// </summary>
public class NotFoundException : BusinessException
{
    /// <summary>
    /// The http status code response is 404
    /// </summary>
    public override HttpStatusCode HttpStatusCode { get; } = HttpStatusCode.NotFound;

    public NotFoundException(
        string code,
        string? systemMessage = null,
        Exception? innerException = null)
        : base(code, systemMessage, innerException)
    {
        HResult = int.Parse(code);
        Code = code;
        SystemMessage = systemMessage;
    }

    /// <summary>Câu = <c>Description</c> của <paramref name="code"/> điền <paramref name="messageArgs"/> vào <c>{0}</c>, <c>{1}</c>…</summary>
    public NotFoundException(
        string code,
        ErrorMessageArgs messageArgs,
        string? systemMessage = null,
        Exception? innerException = null)
        : base(code, messageArgs, systemMessage, innerException)
    {
    }
}