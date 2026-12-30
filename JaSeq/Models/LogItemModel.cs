using System;

using SensorAutoTestServiceStandard;
using SensorCoreStandard.Log;

namespace JaSeq.Models;

/// <summary>
/// 公共日志条目：一条已经成型的日志快照。
/// <para>本类型是日志集合的元素，只在 UI 线程由主视图模型批量写入，写入后不再变更，
/// 因此全部用 <c>init</c> 自动属性 —— 日志量可达数百条，每条都挂一个变更通知既浪费内存，
/// 也会让列表在新增时产生大量无谓的重绘。</para>
/// </summary>
public class LogItemModel : ATSModelBase
{
    /// <summary>日志产生时刻，界面按 <c>HH:mm:ss</c> 显示。</summary>
    public DateTime Timestamp { get; init; } = DateTime.Now;

    /// <summary>日志级别，决定面板里的配色与级别徽标文字。</summary>
    public LogLevel Level { get; init; } = LogLevel.通知;

    /// <summary>日志正文；缺省为空字符串，避免界面出现空白或 null 文本。</summary>
    public string Message { get; init; } = string.Empty;

    /// <summary>日志来源，通常取发起记录的类名，用于区分是哪个模块打的日志。</summary>
    public string Source { get; init; } = string.Empty;
}
