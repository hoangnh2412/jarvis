using System.ComponentModel.DataAnnotations;
using Platform.DDD.Domain.Shared.ExceptionHandling;

namespace Platform.Modules.Files;

/// <summary>Business error codes for the Files module (988xx).</summary>
public class FileErrorCode : IErrorCode
{
    [Display(Description = "Path must not contain '.' or '..' segments.")]
    public const string InvalidPath = "98801";

    [Display(Description = "Folder tree browse is not supported for the active blob provider. Register a matching IFileTreeProvider (e.g. UseSharePointTree, UseSynologyTree).")]
    public const string TreeNotSupported = "98802";

    [Display(Description = "A required field is missing or empty.")]
    public const string RequiredField = "98803";

    [Display(Description = "Cannot move an item into itself or one of its subfolders.")]
    public const string InvalidMove = "98804";

    [Display(Description = "Batch request must not contain duplicate paths.")]
    public const string DuplicatePath = "98805";

    [Display(Description = "Uploaded file must not be empty.")]
    public const string EmptyFile = "98806";

    [Display(Description = "Request body is required.")]
    public const string RequestBodyRequired = "98807";

    [Display(Description = "Provided field cannot be empty or whitespace.")]
    public const string WhitespaceField = "98808";

    [Display(Description = "The operation is not supported by the active blob provider.")]
    public const string NotSupported = "98809";

    /// <summary>Default user-facing message for <paramref name="code"/> (catalog <see cref="ErrorCodeHelper"/>).</summary>
    public static string Message(string code)
    {
        var message = ErrorCodeHelper.GetMessage(code);
        return string.IsNullOrEmpty(message) ? "The file request is invalid." : message;
    }
}
