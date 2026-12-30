using Avalonia.Controls.Notifications;
using Avalonia.Threading;
using JaSeq.Common;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using WindowNotificationManager = Ursa.Controls.WindowNotificationManager;

namespace JaSeq.DataHelper
{
    public partial class DataClient : DataClient_Base
    {
        /// <summary>
        /// 同屏最多保留的通知条数，超出后自动顶掉最旧的一条，避免连续操作时糊满屏幕。
        /// </summary>
        private const int MaxNotificationItems = 3;

        /// <summary>
        /// 普通提示（成功 / 信息 / 警告）的停留时长。
        /// </summary>
        private static readonly TimeSpan NotificationLifetime = TimeSpan.FromSeconds(5);

        /// <summary>
        /// 错误提示的停留时长：比普通提示长，便于留意，但不再长期驻留遮挡界面。
        /// </summary>
        private static readonly TimeSpan ErrorNotificationLifetime = TimeSpan.FromSeconds(30);

        /// <summary>
        /// 普通提示的去重窗口：同一内容在窗口内只显示一次，抑制界面与后台线程同时触发的重复提示。
        /// </summary>
        private static readonly TimeSpan NotificationDedupeWindow = TimeSpan.FromSeconds(3);

        /// <summary>
        /// 错误提示的去重窗口：心跳重连等自动链路会周期性失败，界面每秒弹一条没有意义，
        /// 但日志仍按次记录，因此这里只抑制显示。
        /// </summary>
        private static readonly TimeSpan ErrorNotificationDedupeWindow = TimeSpan.FromSeconds(60);

        private readonly object _notificationLock = new();

        /// <summary>
        /// 最近显示过的通知（级别|内容 → 显示时间），用于短窗口去重。
        /// </summary>
        private readonly Dictionary<string, DateTime> _recentNotifications = new();

        /// <summary>
        /// 周期性提示的上次显示时间，键为调用方提供的提示标识。
        /// </summary>
        private readonly ConcurrentDictionary<string, DateTime> _periodicNotificationTimes = new();

        private WindowNotificationManager? _manager;

        public WindowNotificationManager? NotificationManager
        {
            get
            {
                if (_manager == null)
                {
                    var topLeave = GlobalSingletonHelper.TopLevel;
                    if (topLeave == null)
                    {
                        // 窗口尚未就绪时不要缓存实例，否则通知管理器会永久失效。
                        return null;
                    }

                    // 通知放在右下角：右上角是自绘标题栏的窗口按钮和页面操作按钮，
                    // 从上方弹出的通知会直接盖住最小化 / 关闭，影响交互。
                    _manager = new WindowNotificationManager(topLeave)
                    {
                        Position = NotificationPosition.BottomRight,
                        MaxItems = MaxNotificationItems
                    };
                }

                return _manager;
            }
            set { _manager = value; }
        }

        public event Action ShadeOpen; //声明事件

        public event Action ShadeClose; //声明事件
        public event Action<NotificationType, string, Exception> AddLoggerErrorEvent; //声明事件

        /// <summary>
        /// 业务提示事件：任何级别的提示都会触发，由主视图模型统一收进日志面板。
        /// <para>用它替代逐条弹窗，连续操作时只在日志里留痕，不再遮挡窗口按钮。</para>
        /// </summary>
        public event Action<NotificationType, string> NotificationRaised;
        /// <summary>
        /// 打开遮罩层
        /// </summary>
        public void OpenShadeState()
        {
            ShadeOpen?.Invoke();
        }

        /// <summary>
        /// 关闭遮罩层
        /// </summary>
        public void CloseShadeState()
        {
            ShadeClose?.Invoke();
        }

        /// <summary>
        /// 执行带遮罩的无返回值操作
        /// </summary>
        /// <summary>
        /// 执行带遮罩的无返回值操作（单个任务）
        /// </summary>
        /// <param name="asyncAction">异步操作</param>
        public async Task ExecuteWithShadeBorderAsync(Func<Task> asyncAction)
        {
            OpenShadeState();

            await Task.Run(() =>
            {
                try
                {
                    asyncAction.Invoke().Wait();
                }
                catch (Exception ex)
                {
                    HandleException(ex);
                }
            });

            CloseShadeState();
        }
        /// <summary>
        /// 统一异常处理逻辑
        /// </summary>
        /// <param name="ex">异常信息</param>
        public void HandleException(Exception ex)
        {
            // 解包AggregateException（Task.Run/Wait可能产生的包装异常）
            var realException = ex is AggregateException aggEx
                ? aggEx.Flatten().InnerException ?? ex
                : ex;

            var (category, userTip, realEx) = ExceptionHandler.HandleException(ex);

            // 统一弹窗提示（保留原始异常便于排查）
            AlertNotificationMsg(NotificationType.Error, userTip, realEx);
        }
        public void AlertNotificationMsg(string msg, Exception? ex = null)
        {
            AlertNotificationMsg(NotificationType.Information, msg, ex);
        }

        /// <summary>
        /// 统一的操作反馈出口：写入日志面板，仅错误级别额外弹窗。
        /// <para>连续打开 SSH、启停端口转发等操作会产生多条反馈，全部弹窗会糊满右上角并遮住最小化按钮，
        /// 因此这里默认只记录日志；错误属于用户必须立刻知晓的失败，才保留一条受去重保护的弹窗。</para>
        /// </summary>
        /// <param name="type">反馈级别。</param>
        /// <param name="msg">反馈正文。</param>
        /// <param name="ex">关联异常，仅错误级别用于写入文件日志。</param>
        public void AlertNotificationMsg(NotificationType type, string msg, Exception? ex = null)
        {
            if (string.IsNullOrWhiteSpace(msg))
            {
                return;
            }

            // 先写日志：级别、来源与时刻都在面板里留痕，用户可随时回看
            NotificationRaised?.Invoke(type, msg);

            if (type != NotificationType.Error)
            {
                return;
            }

            // 日志按次记录，不受界面去重影响，保证出问题时可回溯
            AddLoggerErrorEvent?.Invoke(NotificationType.Error, msg, ex);
            ShowNotification(type, msg);
        }

        /// <summary>
        /// 周期性提示：同一标识在指定间隔内只弹一次。
        /// 用于心跳、自动重连、转发恢复等会按固定周期反复触发的场景。
        /// </summary>
        /// <param name="key">提示标识，相同标识共享限流窗口。</param>
        /// <param name="type">通知级别。</param>
        /// <param name="msg">通知正文。</param>
        /// <param name="interval">最短提示间隔。</param>
        public void AlertNotificationPeriodically(string key, NotificationType type, string msg, TimeSpan interval)
        {
            var now = DateTime.UtcNow;
            var last = _periodicNotificationTimes.GetOrAdd(key, DateTime.MinValue);
            if (now - last < interval)
            {
                return;
            }

            _periodicNotificationTimes[key] = now;
            AlertNotificationMsg(type, msg);
        }

        /// <summary>
        /// 在右下角弹出一条提示，并过滤短时间内的重复内容。
        /// <para>目前只有错误级别会走到这里：普通反馈一律只进日志面板，避免连续操作时弹窗堆叠遮挡界面。</para>
        /// </summary>
        /// <param name="type">通知级别，决定停留时长与去重窗口。</param>
        /// <param name="msg">通知正文。</param>
        private void ShowNotification(NotificationType type, string msg)
        {
            if (string.IsNullOrWhiteSpace(msg) || !TryReserveNotification(type, msg))
            {
                return;
            }

            var lifetime = type == NotificationType.Error ? ErrorNotificationLifetime : NotificationLifetime;

            // 用 Post 而不是 Invoke：后台线程（心跳重连、端口恢复）不应为等待界面而阻塞。
            Dispatcher.UIThread.Post(() => NotificationManager?.Show(msg, type, lifetime), DispatcherPriority.Background);
        }

        /// <summary>
        /// 判断该通知是否允许显示：相同内容在对应级别的去重窗口内只放行一次。
        /// </summary>
        /// <param name="type">通知级别。</param>
        /// <param name="msg">通知正文。</param>
        /// <returns>允许显示返回 true。</returns>
        private bool TryReserveNotification(NotificationType type, string msg)
        {
            var key = $"{(int)type}|{msg}";
            var now = DateTime.UtcNow;
            var window = type == NotificationType.Error ? ErrorNotificationDedupeWindow : NotificationDedupeWindow;

            lock (_notificationLock)
            {
                if (_recentNotifications.TryGetValue(key, out var last) && now - last < window)
                {
                    return false;
                }

                _recentNotifications[key] = now;
                PruneExpiredNotifications(now);
                return true;
            }
        }

        /// <summary>
        /// 清理已过期的去重记录，避免程序长时间运行时字典无限增长。
        /// </summary>
        /// <param name="now">当前 UTC 时间。</param>
        private void PruneExpiredNotifications(DateTime now)
        {
            if (_recentNotifications.Count <= 32)
            {
                return;
            }

            var expiredKeys = new List<string>();
            foreach (var pair in _recentNotifications)
            {
                if (now - pair.Value >= ErrorNotificationDedupeWindow)
                {
                    expiredKeys.Add(pair.Key);
                }
            }

            foreach (var key in expiredKeys)
            {
                _recentNotifications.Remove(key);
            }

            // 极端情况下（短时间出现大量不同内容）仍然超限，丢弃最早的一条，保证字典不会无限增长。
            if (_recentNotifications.Count > 64)
            {
                var oldestKey = string.Empty;
                var oldestTime = DateTime.MaxValue;
                foreach (var pair in _recentNotifications)
                {
                    if (pair.Value < oldestTime)
                    {
                        oldestTime = pair.Value;
                        oldestKey = pair.Key;
                    }
                }

                if (oldestKey.Length > 0)
                {
                    _recentNotifications.Remove(oldestKey);
                }
            }
        }
    }
}
