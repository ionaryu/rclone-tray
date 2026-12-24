using System.Globalization;

namespace RcloneTray;

internal enum UiLanguage
{
    English,
    Korean
}

/// <summary>
/// Selects one UI language for the lifetime of the process. Korean Windows
/// display language uses Korean; every other display language uses English.
/// RCLONETRAY_LANG=en or ko overrides the Windows setting when a manual choice
/// is useful (the installer's language choice is independent).
/// </summary>
internal static class Ui
{
    private static readonly object Gate = new();
    private static UiStrings? _current;
    private static UiLanguage _language;

    public static UiLanguage Language
    {
        get
        {
            lock (Gate)
            {
                EnsureInitialized();
                return _language;
            }
        }
    }

    public static UiStrings Strings
    {
        get
        {
            lock (Gate)
            {
                EnsureInitialized();
                return _current!;
            }
        }
    }

    public static void Initialize(UiLanguage? language = null)
    {
        lock (Gate)
        {
            var chosen = language ?? ReadConfiguredLanguage() ?? DetectSystemLanguage();
            _language = chosen;
            _current = chosen == UiLanguage.Korean
                ? new KoreanUiStrings()
                : new EnglishUiStrings();
        }
    }

    internal static UiLanguage DetectSystemLanguage()
    {
        var languageId = NativeMethods.GetUserDisplayLanguageId();
        if (languageId != 0)
            return FromLanguageId(languageId);

        return string.Equals(
            CultureInfo.CurrentUICulture.TwoLetterISOLanguageName,
            "ko",
            StringComparison.OrdinalIgnoreCase)
            ? UiLanguage.Korean
            : UiLanguage.English;
    }

    internal static UiLanguage FromLanguageId(int languageId) =>
        (languageId & 0x03FF) == 0x0012 ? UiLanguage.Korean : UiLanguage.English;

    private static void EnsureInitialized()
    {
        if (_current is null)
            Initialize();
    }

    private static UiLanguage? ReadConfiguredLanguage()
    {
        var value = Environment.GetEnvironmentVariable("RCLONETRAY_LANG")?.Trim().ToLowerInvariant();
        return value switch
        {
            "ko" or "ko-kr" or "korean" => UiLanguage.Korean,
            "en" or "en-us" or "english" => UiLanguage.English,
            _ => null
        };
    }
}
