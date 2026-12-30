using System.Collections.ObjectModel;
using System.Collections.Specialized;

using Avalonia.Threading;

using JaSeq.Common;

using SensorAutoTestServiceStandard;

namespace JaSeq.Models;

/// <summary>
/// 日志面板数据：面板展开状态、日志开关与集中管理的公共日志集合。
/// <para>日志集合由 <see cref="ViewModels.MainViewModel.AddLog"/> 统一写入 —— 任何页面、
/// 任何线程产生的日志都汇聚到同一个集合，界面只读不写，因此各页面不必各自维护一份日志。</para>
/// <para>用日志面板替代逐条弹出通知：连续操作（打开 SSH、启停端口转发）只会在面板里追加记录，
/// 不会在右上角堆叠弹窗遮挡窗口按钮。</para>
/// </summary>
public class LogPanelModel : ATSModelBase
{
    /// <summary>面板最多保留的日志条数；超出后从最旧一端丢弃，避免长时间运行后内存与渲染开销无限增长。</summary>
    public const int MaxLogCount = 500;

    /// <summary>
    /// 初始化日志面板数据，并接管日志集合的计数同步。
    /// </summary>
    public LogPanelModel()
    {
        Logs.CollectionChanged += OnLogsChanged;
    }

    private bool _isLogPanelExpanded;

    /// <summary>日志面板是否展开，由顶栏「日志」按钮切换；默认收起，靠顶栏指示灯提示有新日志。</summary>
    public bool IsLogPanelExpanded
    {
        get { return _isLogPanelExpanded; }
        set
        {
            // 开关可能被后台业务触发，统一切回 UI 线程再改，避免绑定通知在非 UI 线程发出
            if (Dispatcher.UIThread != null && !Dispatcher.UIThread.CheckAccess())
            {
                Dispatcher.UIThread.Invoke(() => IsLogPanelExpanded = value);
            }
            else
            {
                SetProperty(ref _isLogPanelExpanded, value);
                if (value)
                {
                    // 展开即视为已读，顶栏提醒灯随之熄灭
                    HasUnreadLog = false;
                }
            }
        }
    }

    private bool _hasUnreadLog;

    /// <summary>
    /// 面板收起期间是否有新日志未查看，用于顶栏按钮上的指示灯提醒。
    /// <para>通知不再弹窗后，用户需要一处「有新日志」的可见信号，否则容易误以为操作没有响应。</para>
    /// </summary>
    public bool HasUnreadLog
    {
        get { return _hasUnreadLog; }
        private set
        {
            if (Dispatcher.UIThread != null && !Dispatcher.UIThread.CheckAccess())
            {
                // 用 Post 而不是 Invoke：后台线程记录日志时不应为刷新指示灯而等待界面
                Dispatcher.UIThread.Post(() => HasUnreadLog = value);
            }
            else
            {
                SetProperty(ref _hasUnreadLog, value);
            }
        }
    }

    /// <summary>
    /// 记录了一条新日志：面板收起时点亮顶栏指示灯。
    /// </summary>
    public void MarkUnread()
    {
        if (!_isLogPanelExpanded)
        {
            HasUnreadLog = true;
        }
    }

    /// <summary>
    /// 清除未读标记，供清空日志后复位指示灯。
    /// </summary>
    public void ClearUnread()
    {
        HasUnreadLog = false;
    }

    private bool _isLoggingEnabled = true;

    /// <summary>
    /// 界面日志开关：关闭后不再向日志面板收集新日志（文件日志不受影响）。
    /// <para>用于长时间无人值守运行时抑制界面刷新开销；默认开启，保证操作反馈可见。</para>
    /// </summary>
    public bool IsLoggingEnabled
    {
        get { return _isLoggingEnabled; }
        set
        {
            if (Dispatcher.UIThread != null && !Dispatcher.UIThread.CheckAccess())
            {
                Dispatcher.UIThread.Invoke(() => IsLoggingEnabled = value);
            }
            else
            {
                SetProperty(ref _isLoggingEnabled, value);
            }
        }
    }

    /// <summary>公共日志集合，最新一条固定在索引 0。</summary>
    public ObservableCollection<LogItemModel> Logs { get; } = new ThreadSafeObservableCollection<LogItemModel>();

    private int _logCount;

    /// <summary>当前日志条数，随集合增删自动同步，供面板标题显示。</summary>
    public int LogCount
    {
        get { return _logCount; }
        private set { SetProperty(ref _logCount, value); }
    }

    private bool _isEmpty = true;

    /// <summary>集合是否为空，供面板显示空状态提示。</summary>
    public bool IsEmpty
    {
        get { return _isEmpty; }
        private set { SetProperty(ref _isEmpty, value); }
    }

    /// <summary>
    /// 集合增删后同步派生的计数与空状态。
    /// </summary>
    /// <param name="sender">事件源。</param>
    /// <param name="e">集合变更参数。</param>
    private void OnLogsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        LogCount = Logs.Count;
        IsEmpty = Logs.Count == 0;
    }
}
