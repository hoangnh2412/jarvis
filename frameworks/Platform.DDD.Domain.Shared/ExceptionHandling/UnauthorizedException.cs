using System.Net;

namespace Platform.DDD.Domain.Shared.ExceptionHandling;

public class UnauthorizedException : BusinessException
{
    /// <summary>
    /// The http status code response is 401
    /// </summary>
    public override HttpStatusCode HttpStatusCode { get; } = HttpStatusCode.Unauthorized;

    public UnauthorizedException(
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
    public UnauthorizedException(
        string code,
        ErrorMessageArgs messageArgs,
        string? systemMessage = null,
        Exception? innerException = null)
        : base(code, messageArgs, systemMessage, innerException)
    {
    }
}
