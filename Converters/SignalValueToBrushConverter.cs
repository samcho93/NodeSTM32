using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using NodeSTM32.Themes;

namespace NodeSTM32.Converters;

/// <summary>SignalValue → 포트 색상 변환기
/// -1(비활성) → 테마 기본 포트색, 0(LOW) → 빨강, >0(HIGH) → 초록
/// ConverterParameter: "output" → PortOutputDotBrush, 그 외 → PortInputDotBrush</summary>
public class SignalValueToBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is double sig)
        {
            if (sig < 0)
            {
                // 비활성 상태: 테마 기본 포트 색상 반환 (input=녹색, output=주황)
                string portDir = parameter as string ?? "input";
                string key = portDir == "output" ? "PortOutputDotBrush" : "PortInputDotBrush";
                return Application.Current.TryFindResource(key) ?? DependencyProperty.UnsetValue;
            }

            if (sig == 0)
                return new SolidColorBrush(ThemeManager.IsLight
                    ? Color.FromRgb(0xCC, 0x22, 0x22)   // Light: 진한 빨강
                    : Color.FromRgb(0xFF, 0x44, 0x44));  // Dark: 밝은 빨강

            // sig > 0 → HIGH
            return new SolidColorBrush(ThemeManager.IsLight
                ? Color.FromRgb(0x00, 0x88, 0x00)   // Light: 진한 초록
                : Color.FromRgb(0x00, 0xFF, 0x00));  // Dark: 밝은 초록
        }

        return DependencyProperty.UnsetValue;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotImplementedException();
}
