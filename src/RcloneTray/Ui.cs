using System.Globalization;
using Microsoft.Win32;

namespace RcloneTray;

internal enum UiLanguage
{
    English,
    Korean
}

/// <summary>
/// Selects the UI language for the lifetime of the process. An explicit choice
/// saved from the tray menu wins over the Windows display language, and the
/// per-launch RCLONETRAY_LANG override wins over both (the installer's language
/// choice is independent).
/// </summary>
internal static class Ui
{
    private const string SettingsKeyPath = AppSettings.RegistryKeyPath;
    private const string LanguageValueName = "Language";
    private const string LanguageCodeEnglish = "en";
    private const string LanguageCodeKorean = "ko";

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
            var chosen = language ?? ReadConfiguredLanguage() ?? ReadSavedLanguage() ?? DetectSystemLanguage();
            ApplyLanguage(chosen);
        }
    }

    /// <summary>
    /// Switches the language of this process. The caller is responsible for
    /// refreshing already-created UI surfaces and for saving the preference.
    /// </summary>
    public static void SetLanguage(UiLanguage language)
    {
        lock (Gate)
        {
            ApplyLanguage(language);
        }
    }

    public static void SaveLanguage(UiLanguage language)
    {
        using var key = Registry.CurrentUser.CreateSubKey(SettingsKeyPath, writable: true)
            ?? throw new InvalidOperationException(Ui.Strings.ErrorLanguageRegistryOpen);
        key.SetValue(
            LanguageValueName,
            language == UiLanguage.Korean ? LanguageCodeKorean : LanguageCodeEnglish,
            RegistryValueKind.String);
    }

    private static void ApplyLanguage(UiLanguage language)
    {
        _language = language;
        _current = language == UiLanguage.Korean
            ? new KoreanUiStrings()
            : new EnglishUiStrings();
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
        var value = Environment.GetEnvironmentVariable("RCLONETRAY_LANG");
        return ParseLanguage(value);
    }

    private static UiLanguage? ReadSavedLanguage()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(SettingsKeyPath, writable: false);
            return ParseLanguage(key?.GetValue(LanguageValueName) as string);
        }
        catch
        {
            return null;
        }
    }

    private static UiLanguage? ParseLanguage(string? value) =>
        value?.Trim().ToLowerInvariant() switch
        {
            "ko" or "ko-kr" or "korean" => UiLanguage.Korean,
            "en" or "en-us" or "english" => UiLanguage.English,
            _ => null
        };
}
