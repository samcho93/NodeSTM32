using System.Windows;
using System.Windows.Media;

namespace NodeSTM32.Themes;

public enum AppTheme { Dark, Light }

public static class ThemeManager
{
    private static AppTheme _current = AppTheme.Dark;

    public static AppTheme Current => _current;
    public static bool IsLight => _current == AppTheme.Light;

    /// <summary>테마 변경 시 발생 이벤트</summary>
    public static event Action<AppTheme>? ThemeChanged;

    public static void ApplyTheme(AppTheme theme)
    {
        _current = theme;
        var dict = Application.Current.Resources.MergedDictionaries;

        if (dict.Count > 0)
            dict.RemoveAt(0);

        var themeUri = theme switch
        {
            AppTheme.Light => new Uri("Themes/LightTheme.xaml", UriKind.Relative),
            _ => new Uri("Themes/DarkTheme.xaml", UriKind.Relative)
        };

        dict.Insert(0, new ResourceDictionary { Source = themeUri });
        ThemeChanged?.Invoke(theme);
    }

    public static void Toggle()
    {
        ApplyTheme(_current == AppTheme.Dark ? AppTheme.Light : AppTheme.Dark);
    }

    /// <summary>베이스 Hex 색상으로 테마에 맞는 HeaderBrush 생성</summary>
    public static LinearGradientBrush MakeHeaderBrush(string hex)
    {
        try
        {
            var c = (Color)ColorConverter.ConvertFromString(hex);

            if (IsLight)
            {
                // 라이트 모드: 색상을 밝게 (흰색과 55% 혼합)
                c = Color.FromRgb(
                    (byte)Math.Min(255, c.R + (255 - c.R) * 0.55),
                    (byte)Math.Min(255, c.G + (255 - c.G) * 0.55),
                    (byte)Math.Max(0, c.B + (255 - c.B) * 0.55));

                return new LinearGradientBrush(c, Color.FromRgb(
                    (byte)Math.Max(0, c.R - 20),
                    (byte)Math.Max(0, c.G - 20),
                    (byte)Math.Max(0, c.B - 20)), 135);
            }
            else
            {
                // 다크 모드: 원본 색상 + 살짝 어둡게 그라데이션
                return new LinearGradientBrush(c, Color.FromRgb(
                    (byte)Math.Max(0, c.R - 30),
                    (byte)Math.Max(0, c.G - 30),
                    (byte)Math.Max(0, c.B - 30)), 135);
            }
        }
        catch
        {
            return new LinearGradientBrush(Colors.Gray, Colors.DarkGray, 135);
        }
    }
}
