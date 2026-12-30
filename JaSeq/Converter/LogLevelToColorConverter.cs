using System;
using System.Globalization;

using Avalonia.Data;
using Avalonia.Data.Converters;
using Avalonia.Media;

using SensorCoreStandard.Log;

namespace JaSeq.Converter;

/// <summary>
/// 日志级别转颜色转换器，为日志条目提供前景色、浅色底、描边与左侧色条四种取值。
/// <para>配色沿用软件外壳既有的语义色（红=错误、橙=警告、主色蓝=通知、灰=调试），
/// 保证日志面板与其它页面的状态色一致。</para>
/// </summary>
public class LogLevelToColorConverter : IValueConverter
{
    private static readonly IBrush ErrorBrush = new SolidColorBrush(Color.Parse("#C31F1F"));

    private static readonly IBrush ErrorSoftBrush = new SolidColorBrush(Color.Parse("#FBF2F2"));

    private static readonly IBrush WarningBrush = new SolidColorBrush(Color.Parse("#C46A00"));

    private static readonly IBrush WarningSoftBrush = new SolidColorBrush(Color.Parse("#FBF6EC"));

    private static readonly IBrush InfoBrush = new SolidColorBrush(Color.Parse("#234B84"));

    private static readonly IBrush InfoSoftBrush = new SolidColorBrush(Color.Parse("#EDF4FF"));

    private static readonly IBrush DebugBrush = new SolidColorBrush(Color.Parse("#6E8095"));

    private static readonly IBrush DebugSoftBrush = new SolidColorBrush(Color.Parse("#F2F5FA"));

    private static readonly IBrush CustomBrush = new SolidColorBrush(Color.Parse("#5B4B9E"));

    private static readonly IBrush CustomSoftBrush = new SolidColorBrush(Color.Parse("#F3F1FB"));

    // 描边比浅色底再深一档，否则条目边框与底色同色，等于没有边框
    private static readonly IBrush ErrorBorderBrush = new SolidColorBrush(Color.Parse("#F0D5D5"));

    private static readonly IBrush WarningBorderBrush = new SolidColorBrush(Color.Parse("#F0DFC7"));

    private static readonly IBrush InfoBorderBrush = new SolidColorBrush(Color.Parse("#D6E4F7"));

    private static readonly IBrush DebugBorderBrush = new SolidColorBrush(Color.Parse("#DFE7F0"));

    private static readonly IBrush CustomBorderBrush = new SolidColorBrush(Color.Parse("#DFD9F0"));

    /// <summary>
    /// 将日志级别转换为画刷。
    /// </summary>
    /// <param name="value">源值，通常为 <see cref="LogLevel"/>；也兼容枚举名文本。</param>
    /// <param name="targetType">目标属性类型。</param>
    /// <param name="parameter">
    /// 转换参数，取值 <c>Fg</c>（深色前景，缺省）、<c>Bg</c>（浅色底）、
    /// <c>Border</c>（浅色描边）、<c>Accent</c>（饱和色，用于左侧色条与级别徽标底）。
    /// </param>
    /// <param name="culture">区域性信息。</param>
    /// <returns>该级别对应的画刷；无法识别的级别按「通知」处理。</returns>
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        LogLevel level = ResolveLevel(value);
        string mode = parameter as string ?? "Fg";

        (IBrush strong, IBrush soft, IBrush border) = level switch
        {
            LogLevel.错误 => (ErrorBrush, ErrorSoftBrush, ErrorBorderBrush),
            LogLevel.警告 => (WarningBrush, WarningSoftBrush, WarningBorderBrush),
            LogLevel.通知 => (InfoBrush, InfoSoftBrush, InfoBorderBrush),
            LogLevel.调试 => (DebugBrush, DebugSoftBrush, DebugBorderBrush),
            LogLevel.自定义 => (CustomBrush, CustomSoftBrush, CustomBorderBrush),
            _ => (InfoBrush, InfoSoftBrush, InfoBorderBrush),
        };

        return mode switch
        {
            "Bg" => soft,
            "Border" => border,
            _ => strong,
        };
    }

    /// <summary>
    /// 逆向转换，本项目不使用。
    /// </summary>
    /// <param name="value">目标值。</param>
    /// <param name="targetType">源类型。</param>
    /// <param name="parameter">转换参数。</param>
    /// <param name="culture">区域性信息。</param>
    /// <returns>绑定通知对象，保持只读。</returns>
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return new BindingNotification(value);
    }

    /// <summary>
    /// 把绑定传入的值归一为 <see cref="LogLevel"/>。
    /// </summary>
    /// <param name="value">绑定源值，可能是枚举本身，也可能是枚举名文本。</param>
    /// <returns>归一后的级别，无法识别时返回「通知」。</returns>
    private static LogLevel ResolveLevel(object? value)
    {
        if (value is LogLevel level)
        {
            return level;
        }

        // 部分日志来源以文本形式携带级别名，这里按枚举名再解析一次，避免整行变成无色
        if (value is string text && Enum.TryParse(text, ignoreCase: true, out LogLevel parsed))
        {
            return parsed;
        }

        return LogLevel.通知;
    }
}
