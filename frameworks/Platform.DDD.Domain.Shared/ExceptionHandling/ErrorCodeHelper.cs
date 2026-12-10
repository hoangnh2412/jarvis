using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Reflection;
using Platform.DDD.Domain.Shared.Utility;

namespace Platform.DDD.Domain.Shared.ExceptionHandling;

public static class ErrorCodeHelper
{
    private static volatile Dictionary<string, string>? _errorCodes;
    private static int _scannedAssemblyCount;
    private static readonly object _lock = new();

    /// <summary>Mã đúng format Platform: 5 chữ số, có thể kèm tiền tố <c>{EntryAssembly}:</c> như trên dây.</summary>
    public static bool IsErrorCode(string? code)
    {
        if (string.IsNullOrWhiteSpace(code))
            return false;

        var raw = code[(code.LastIndexOf(':') + 1)..];
        return raw.Length == 5 && raw.All(char.IsAsciiDigit);
    }

    /// <summary>Câu (<c>Description</c>) của mã; nhận cả dạng có tiền tố <c>{EntryAssembly}:</c>. Không phải mã hoặc không có trong catalog ⇒ chuỗi rỗng.</summary>
    public static string GetMessage(string code)
    {
        if (!IsErrorCode(code))
            return string.Empty;

        code = code[(code.LastIndexOf(':') + 1)..];
        if (GetAllErrorCodes().TryGetValue(code, out string? value))
            return value;

        // Catalog dựng từ assembly đã nạp; module nạp muộn hơn ⇒ dựng lại khi tra trượt và số assembly đã đổi.
        var rebuilt = RebuildIfAssembliesChanged();
        if (rebuilt is not null && rebuilt.TryGetValue(code, out value))
            return value;

        return string.Empty;
    }

    /// <summary>
    /// Câu của <paramref name="code"/> điền <paramref name="messageArgs"/> vào <c>{0}</c>, <c>{1}</c>… (định dạng invariant).
    /// Câu mẫu và số tham số lệch nhau ⇒ trả nguyên câu mẫu, không để lỗi định dạng che lỗi nghiệp vụ.
    /// </summary>
    public static string GetMessage(string code, ErrorMessageArgs? messageArgs)
    {
        var template = GetMessage(code);
        if (string.IsNullOrEmpty(template) || messageArgs is null)
            return template;

        try
        {
            return string.Format(CultureInfo.InvariantCulture, template, messageArgs.Values.ToArray());
        }
        catch (FormatException)
        {
            return template;
        }
    }

    /// <summary>
    /// Error codes discovered from all <see cref="IErrorCode"/> implementations (field constant + <see cref="DisplayAttribute.Description"/>).
    /// </summary>
    public static IReadOnlyDictionary<string, string> GetErrorCodeCatalog() =>
        new Dictionary<string, string>(GetAllErrorCodes(), StringComparer.Ordinal);

    private static Dictionary<string, string> GetAllErrorCodes()
    {
        var catalog = _errorCodes;
        if (catalog is not null)
            return catalog;

        lock (_lock)
        {
            catalog = _errorCodes;
            if (catalog is not null)
                return catalog;

            var assemblyCount = AppDomain.CurrentDomain.GetAssemblies().Length;
            catalog = BuildCatalog();
            _scannedAssemblyCount = assemblyCount;
            _errorCodes = catalog;
            return catalog;
        }
    }

    /// <summary>
    /// Dựng lại khi số assembly đổi so với lần quét trước; trả catalog mới hoặc <c>null</c> khi không cần dựng.
    /// Catalog cũ giữ nguyên cho tới khi bản mới dựng xong — lỗi khi dựng lại không làm mất catalog đang dùng.
    /// </summary>
    private static Dictionary<string, string>? RebuildIfAssembliesChanged()
    {
        if (AppDomain.CurrentDomain.GetAssemblies().Length == Volatile.Read(ref _scannedAssemblyCount))
            return null;

        lock (_lock)
        {
            var assemblyCount = AppDomain.CurrentDomain.GetAssemblies().Length;
            if (assemblyCount == _scannedAssemblyCount)
                return _errorCodes;

            // Ghi số assembly trước: dựng lỗi (trùng mã…) thì không quét lại ở mỗi lần tra trượt.
            _scannedAssemblyCount = assemblyCount;
            var catalog = BuildCatalog();
            _errorCodes = catalog;
            return catalog;
        }
    }

    private static Dictionary<string, string> BuildCatalog()
    {
        var items = new Dictionary<string, string>();
        var types = TypeHelper.GetAllClassSubTypes<IErrorCode>();
        foreach (var type in types)
        {
            var fields = type.GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly).Where(f => f.IsLiteral && !f.IsInitOnly);
            foreach (var field in fields)
            {
                var displayAttribute = field.GetCustomAttribute<DisplayAttribute>();

                if (displayAttribute == null)
                    continue;

                if (string.IsNullOrEmpty(displayAttribute.Description))
                    continue;

                var value = field.GetValue(null);
                if (value == null)
                    continue;

                items.Add(value.ToString()!, displayAttribute.Description);
            }
        }

        return items;
    }
}
