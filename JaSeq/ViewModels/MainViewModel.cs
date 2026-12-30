using Avalonia.Controls.Notifications;
using Avalonia.Threading;
using SensorCoreStandard.Log;
using SensorTallyStandard;
using SensorTallyStandard.Model;
using JaSeq.Common;
using JaSeq.DataHelper;
using JaSeq.Models;
using System;
using System.Collections.Concurrent;
using System.Collections.ObjectModel;
using System.Threading;
using System.Threading.Tasks;

namespace JaSeq.ViewModels;

public partial class MainViewModel : ATSViewModelBaseV2<MainModel>, ILogAPI<string>
{
    public MainViewModel()
    {
    }

    public static MainViewModel Instance = new MainViewModel();

    private SystemStateVM? _systemState;

    public SystemStateVM SystemState
    {
        get
        {
            if (_systemState == null)
            {
                _systemState = new SystemStateVM();
                _systemState.Model = Model;
                _systemState.Logger = this;
                _systemState.DataClient = DataClient;
                _systemState.StartDaemon();
            }

            return _systemState;
        }
    }

    private SshForwardViewModel? _sshForwardVM = null;

    /// <summary>
    /// SSH 代理（端口转发）业务层。
    /// </summary>
    public SshForwardViewModel SshForwardVM
    {
        get
        {
            if (_sshForwardVM == null)
            {
                _sshForwardVM = new SshForwardViewModel();
                _sshForwardVM.Model = Model;
                _sshForwardVM.Logger = this;
                _sshForwardVM.DataClient = DataClient;
                _sshForwardVM.StartDaemon();

                // 页面数据（端口列表 / 连接状态）在业务层创建后立即初始化，保证首次切到该页即可用。
                _sshForwardVM.Init();
            }

            return _sshForwardVM;
        }
    }

    private DataClient _dataClient;

    public DataClient DataClient
    {
        get
        {
            if (_dataClient == null)
            {
                _dataClient = new DataClient();
            }

            return _dataClient;
        }
    }

    private LogPanelViewModel? _logVM;

    /// <summary>
    /// 日志面板视图模型，顶栏「日志」按钮与右侧面板都绑定到这里。
    /// </summary>
    public LogPanelViewModel LogVM
    {
        get
        {
            if (_logVM == null)
            {
                _logVM = new LogPanelViewModel();
                _logVM.Model = Model;
            }

            return _logVM;
        }
    }

    public void Init()
    {
        //程序初始化启动服务
        //SensorTimeStatisticsHelper.InitAutoStatistics("存储文件名称", "项目编码", "设备编号");
        SensorTimeStatisticsHelper.InitAutoStatistics(DataClient.GetProcessName(), DataClient.GetProjectCode(), "template-1");
        DataClient.ShadeOpen += DevControl_LoadShadeOpen;
        DataClient.ShadeClose += DevControl_LoadShadeClose;
        DataClient.AddLoggerErrorEvent += DevControl_AddLoggerMsgErrorEvent;

        // 业务层提示不再逐条弹窗，统一收进日志面板；先退订再订阅，避免重复初始化时重复记录
        DataClient.NotificationRaised -= DevControl_NotificationRaised;
        DataClient.NotificationRaised += DevControl_NotificationRaised;
    }
    /// <summary>
    /// 更新特定统计信息(statisticaltime无需传入)
    /// </summary>
    /// <returns></returns>
    public async Task UpdateSystemMap()
    {
        var newConfig = new SensorTimeConfig
        {
            projectcode = "RD-Test",
            devcode = "template-1",
            savetype = 0, // 累加模式
            automationcount = 1
        };
        // 根据projectcode，devcode，后台默认时间匹配，    更新productcount，automationcount
        SensorTimeStatisticsHelper.UpdateStatData(newConfig);
    }


    /// <summary>
    /// 获取统计信息
    /// </summary>
    /// <returns></returns>
    public async Task ShowAdminView()
    {
        var all = SensorTimeStatisticsHelper.QueryCurrentFileStatData();

    }
    private void DevControl_AddLoggerMsgErrorEvent(NotificationType param, string msg, Exception ex)
    {
        LogHelper.Error(msg, ex);
    }

    /// <summary>
    /// 业务层提示回调：把 DataClient 发出的提示转成日志条目，替代原先的右上角弹窗。
    /// </summary>
    /// <param name="type">提示级别。</param>
    /// <param name="msg">提示正文。</param>
    private void DevControl_NotificationRaised(NotificationType type, string msg)
    {
        AddLog(ToLogLevel(type), DataClient, msg);
    }

    /// <summary>
    /// 把通知级别映射为日志级别，保证面板里能用同一套语义色区分重要程度。
    /// </summary>
    /// <param name="type">通知级别。</param>
    /// <returns>对应的日志级别。</returns>
    private static SensorCoreStandard.Log.LogLevel ToLogLevel(NotificationType type)
    {
        return type switch
        {
            NotificationType.Error => SensorCoreStandard.Log.LogLevel.错误,
            NotificationType.Warning => SensorCoreStandard.Log.LogLevel.警告,
            _ => SensorCoreStandard.Log.LogLevel.通知,
        };
    }

    private void DevControl_LoadShadeOpen()
    {
        Model.SystemState.LoadIsEnable = true;
    }

    private void DevControl_LoadShadeClose()
    {
        Model.SystemState.LoadIsEnable = false;
    }

    /// <summary>
    /// 界面日志开关，直接转发到日志面板数据节点，保证开关状态与收集行为始终一致。
    /// </summary>
    public bool LoggerSwitchState
    {
        get => Model.Log.IsLoggingEnabled;
        set => Model.Log.IsLoggingEnabled = value;
    }

    /// <summary>
    /// 日志条数，直接取集中管理的日志集合，避免维护两份计数导致界面与实际不一致。
    /// <para>该属性是 ILogAPI 的接口成员，接口要求可写；实际数值由日志集合计算得出，因此赋值被忽略。</para>
    /// </summary>
    public int LogCnt
    {
        get => Model.Log.LogCount;
        set { }
    }

    public SensorCoreStandard.Log.LogLevel RecordLogLevel { get; set; }

    /// <summary>队列积压上限：后台高频打日志时，防止尚未刷入的记录把内存顶爆。</summary>
    private const int MaxPendingLogCount = 2000;

    /// <summary>单批刷入界面的条数；一次插入过多会长时间占用 UI 线程。</summary>
    private const int LogFlushBatchSize = 80;

    /// <summary>待刷入界面的日志队列：日志可能来自任意线程，先入队再由 UI 线程统一写入集合。</summary>
    private readonly ConcurrentQueue<LogItemModel> _pendingLogs = new ConcurrentQueue<LogItemModel>();

    /// <summary>界面刷新任务已排队标记，保证同一时刻最多只有一个待执行的刷新，避免高频日志把消息队列塞满。</summary>
    private int _logFlushScheduled;

    /// <summary>日志清空版本号：清空时自增，让队列中尚未刷入的旧日志在刷新时被识别并丢弃。</summary>
    private int _logClearVersion;

    /// <summary>
    /// 记录一条公共日志，是全局日志的统一入口。
    /// <para>任何线程、任何模块（含各页面视图模型通过 Logger 打的日志）都走这里：
    /// 记录先进入线程安全队列，再由 UI 线程分批插入日志集合，
    /// 因此后台线程不会直接触碰界面集合，面板也不会因为高频日志而卡顿。</para>
    /// </summary>
    /// <param name="level">日志级别，决定面板中的配色与徽标。</param>
    /// <param name="sender">日志来源对象，取其类型名作为来源标识。</param>
    /// <param name="msg">日志正文。</param>
    public override void AddLog(SensorCoreStandard.Log.LogLevel level, object sender, string msg)
    {
        // 日志开关关闭时只保留控制台输出，避免长时间运行下界面做无用刷新
        if (!Model.Log.IsLoggingEnabled)
        {
            Console.WriteLine(msg);
            return;
        }

        string message = msg ?? string.Empty;
        string source = sender?.GetType().Name ?? "System";

        _pendingLogs.Enqueue(new LogItemModel
        {
            Timestamp = DateTime.Now,
            Level = level,
            Message = message,
            Source = source,
        });

        // 积压超限时丢弃最旧的记录：宁可少几条历史日志，也不能让内存无上限增长
        while (_pendingLogs.Count > MaxPendingLogCount && _pendingLogs.TryDequeue(out LogItemModel? _))
        {
        }

        // 面板收起时点亮顶栏指示灯，保证「不弹窗」也不会让人漏掉反馈
        Model.Log.MarkUnread();

        ScheduleLogFlush();
    }

    /// <summary>
    /// 安排一次界面刷新；若已有刷新在排队则直接返回，从而把短时间内的多条日志合并成一批。
    /// </summary>
    private void ScheduleLogFlush()
    {
        if (Dispatcher.UIThread == null)
        {
            // 设计时环境没有 UI 线程，日志留在队列中即可
            return;
        }

        if (Interlocked.Exchange(ref _logFlushScheduled, 1) == 1)
        {
            return;
        }

        Dispatcher.UIThread.Post(FlushPendingLogs, DispatcherPriority.Background);
    }

    /// <summary>
    /// 把队列中的日志分批写入日志集合，最新一条插入到索引 0。
    /// </summary>
    private void FlushPendingLogs()
    {
        try
        {
            ObservableCollection<LogItemModel> logs = Model.Log.Logs;
            int clearVersion = Volatile.Read(ref _logClearVersion);
            int processed = 0;

            while (processed < LogFlushBatchSize && _pendingLogs.TryDequeue(out LogItemModel? item))
            {
                // 本批处理期间发生过清空，剩余积压全部作废，否则清空后旧记录还会重新冒出来
                if (Volatile.Read(ref _logClearVersion) != clearVersion)
                {
                    continue;
                }

                logs.Insert(0, item);
                processed++;
            }

            // 超出展示上限时从尾部（最旧）裁剪，保证长时间运行后列表长度稳定
            while (logs.Count > LogPanelModel.MaxLogCount)
            {
                logs.RemoveAt(logs.Count - 1);
            }
        }
        finally
        {
            Interlocked.Exchange(ref _logFlushScheduled, 0);

            // 本次只处理了单批，队列仍有积压就再排一次，避免日志长期滞留
            if (!_pendingLogs.IsEmpty)
            {
                ScheduleLogFlush();
            }
        }
    }

    /// <summary>
    /// 清空全部公共日志。
    /// <para>自增清空版本号并抽干积压队列，保证「清空」之后界面不会又被在途的旧日志填满。</para>
    /// </summary>
    public void ClearPublicLogs()
    {
        Interlocked.Increment(ref _logClearVersion);

        // 队列里尚未刷入的记录一并作废，否则清空之后它们还会被后续刷新刷回界面
        while (_pendingLogs.TryDequeue(out LogItemModel? _))
        {
        }

        if (Dispatcher.UIThread == null || Dispatcher.UIThread.CheckAccess())
        {
            Model.Log.Logs.Clear();
            Model.Log.ClearUnread();
        }
        else
        {
            Dispatcher.UIThread.Post(
                () =>
                {
                    Model.Log.Logs.Clear();
                    Model.Log.ClearUnread();
                },
                DispatcherPriority.Background);
        }
    }
}
