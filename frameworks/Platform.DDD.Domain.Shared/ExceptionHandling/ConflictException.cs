using System.Net;

namespace Platform.DDD.Domain.Shared.ExceptionHandling;

/// <summary>
/// The class representing exceptions conflict. <br />
/// The request will return HttpStatusCode = 409 (Conflict) <br />
/// Example: <br />
/// - Action create but the resource is duplicated <br />
/// - Action update but the new resource is duplicated
/// </summary>
public class ConflictException : BusinessException
{
    /// <summary>
    /// The http status code response is 409
    /// </summary>
    public override HttpStatusCode HttpStatusCode { get; } = HttpStatusCode.Conflict;

    public ConflictException(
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
    public ConflictException(
        string code,
        ErrorMessageArgs messageArgs,
        string? systemMessage = null,
        Exception? innerException = null)
        : base(code, messageArgs, systemMessage, innerException)
    {
    }
}