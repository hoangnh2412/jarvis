using System.Net;

namespace Platform.DDD.Domain.Shared.ExceptionHandling;

/// <summary>
/// The class representing bad request. <br />
/// The request will return HttpStatusCode = 400 (BadRequest) <br />
/// Example: <br />
/// - Invalid input <br />
/// </summary>
public class BadRequestException : BusinessException
{
    /// <summary>
    /// The http status code response is 400
    /// </summary>
    public override HttpStatusCode HttpStatusCode { get; } = HttpStatusCode.BadRequest;

    public BadRequestException(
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
    public BadRequestException(
        string code,
        ErrorMessageArgs messageArgs,
        string? systemMessage = null,
        Exception? innerException = null)
        : base(code, messageArgs, systemMessage, innerException)
    {
    }
}