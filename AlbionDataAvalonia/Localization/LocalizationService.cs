using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Serilog;
using System;

namespace AlbionDataAvalonia.Localization;

public static class LocalizationService
{
    public const string DefaultLanguage = "vi-VN";
    public const string EnglishLanguage = "en-US";

    private static ResourceDictionary? _currentLanguageDictionary;

    public static string CurrentLanguage { get; private set; } = DefaultLanguage;

    public static event Action? LanguageChanged;

    public static void Initialize(string? language)
    {
        SetLanguage(string.IsNullOrWhiteSpace(language) ? DefaultLanguage : language);
    }

    public static void SetLanguage(string cultureCode)
    {
        try
        {
            var uri = cultureCode == EnglishLanguage
                ? new Uri("avares://AlbionDataAvalonia/Localization/Strings.en-US.axaml")
                : new Uri("avares://AlbionDataAvalonia/Localization/Strings.vi-VN.axaml");

            var newDict = (ResourceDictionary)AvaloniaXamlLoader.Load(uri);

            var app = Application.Current;
            if (app != null)
            {
                if (_currentLanguageDictionary != null)
                {
                    app.Resources.MergedDictionaries.Remove(_currentLanguageDictionary);
                }

                _currentLanguageDictionary = newDict;
                app.Resources.MergedDictionaries.Add(newDict);
                CurrentLanguage = cultureCode;
                LanguageChanged?.Invoke();

                Log.Information("Localization switched to: {CultureCode}", cultureCode);
            }
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Failed to load localization dictionary for {CultureCode}", cultureCode);
        }
    }

    public static string GetString(string key, string fallback = "")
    {
        if (Application.Current?.Resources.TryGetResource(key, null, out var val) == true && val is string str)
        {
            return str;
        }
        return fallback;
    }
}
