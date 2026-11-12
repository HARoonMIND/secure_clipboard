using System.Text.RegularExpressions;

namespace SecureClipboard.Services;

/// <summary>
/// Best-effort detection that a copied text is a password. Windows
/// doesn't tell us which field text was copied from, so we use
/// shape heuristics: password-like length, no whitespace, and a mix
/// of character classes, while ruling out URLs, emails, paths,
/// GUIDs and file names.
/// </summary>
public static class PasswordHeuristics
{
    private static readonly Regex Email =
        new(@"^\S+@\S+\.\S+$", RegexOptions.Compiled);
    private static readonly Regex GuidLike =
        new(@"^[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}$",
            RegexOptions.Compiled);
    private static readonly Regex PathLike =
        new(@"^([A-Za-z]:[\\/]|\\\\|~/)", RegexOptions.Compiled);
    private static readonly Regex FileName =
        new(@"\.(exe|dll|txt|log|png|jpe?g|gif|bmp|svg|docx?|xlsx?|pptx?|pdf|zip|7z|rar|mp[34]|mkv|avi|cs|csproj|sln|json|ya?ml|xml|html?|css|js|ts|py|java|cpp?|h|md)$",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public static bool LooksLikePassword(string raw)
    {
        var s = raw.Trim();
        if (s.Length < 8 || s.Length > 72) return false;
        if (s.Any(char.IsWhiteSpace)) return false;

        if (s.StartsWith("http", StringComparison.OrdinalIgnoreCase) ||
            s.StartsWith("www.", StringComparison.OrdinalIgnoreCase)) return false;
        if (Email.IsMatch(s) || GuidLike.IsMatch(s) ||
            PathLike.IsMatch(s) || FileName.IsMatch(s)) return false;

        var lower = s.Any(char.IsLower);
        var upper = s.Any(char.IsUpper);
        var digit = s.Any(char.IsDigit);
        var symbol = s.Any(c => !char.IsLetterOrDigit(c));

        var classes = (lower ? 1 : 0) + (upper ? 1 : 0) +
                      (digit ? 1 : 0) + (symbol ? 1 : 0);
        return classes >= 3 && (digit || symbol);
    }
}
