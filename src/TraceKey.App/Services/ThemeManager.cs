using System.Windows;
using Microsoft.Win32;
using TraceKey.Core.Models;
using Application = System.Windows.Application;

namespace TraceKey.App.Services;

public sealed class ThemeManager
{
    public void ApplyTheme(ThemeMode mode)
    {
        bool useLight = mode switch
        {
            ThemeMode.Light => true,
            ThemeMode.Dark => false,
            ThemeMode.System => IsWindowsLightTheme(),
            _ => false
        };

        string uri = useLight
            ? "pack://application:,,,/Themes/LightTheme.xaml"
            : "pack://application:,,,/Themes/DarkTheme.xaml";

        var merged = Application.Current.Resources.MergedDictionaries;
        if (merged.Count > 0)
            merged[0] = new ResourceDictionary { Source = new Uri(uri) };
        else
            merged.Add(new ResourceDictionary { Source = new Uri(uri) });
    }

    private static bool IsWindowsLightTheme()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            object? val = key?.GetValue("AppsUseLightTheme");
            return val is int intVal && intVal == 1;
        }
        catch
        {
            return false;
        }
    }
}
