using Avalonia.Controls.Notifications;
using Avalonia.Input.Platform;
using Avalonia.Threading;

using JaSeq.Common;
using JaSeq.DataHelper;
using JaSeq.DataTemplate;
using JaSeq.Models;

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

namespace JaSeq.ViewModels;

/// <summary>
/// SSH 代理（本地端口转发）页面视图模型。
/// 完整链路：注册表读取 JWT Token → 服务端换取 MFA 动态码 → SSH 登录 → 建立本地端口转发。
/// </summary>
public class SshForwardViewModel : ATSViewModelBaseV2<MainModel>
{
    /// <summary>
    /// 数据访问层，由 <see cref="MainViewModel"/> 创建视图模型时注入。
    /// </summary>
    public DataClient DataClient { get; set; } = null!;

    #region 界面输入

    private string _inputLocalPort = "3307";

    /// <summary>
    /// 待新增配置的本地监听端口（字符串形式，便于直接校验用户输入）。
    /// </summary>
    public string InputLocalPort
    {
        get { return _inputLocalPort; }
        set { SetProperty(ref _inputLocalPort, value); }
    }

    private string _inputRemotePort = "3306";

    /// <summary>
    /// 待新增配置的目标端口（相对 SSH 服务端而言）。
    /// </summary>
    public string InputRemotePort
    {
        get { return _inputRemotePort; }
        set { SetProperty(ref _inputRemotePort, value); }
    }

    private string _inputTargetHost = "127.0.0.1";

    /// <summary>
    /// 待新增配置的目标主机，默认本机回环地址。
    /// </summary>
    public string InputTargetHost
    {
        get { return _inputTargetHost; }
        set { SetProperty(ref _inputTargetHost, value); }
    }

    #endregion

    #region 生命周期

    /// <summary>
    /// 页面初始化：恢复端口配置并订阅连接状态变化。
    /// </summary>
    public void Init()
    {
        try
        {
            Model.SshForward.ServerAddress = $"{DefaultHost}:{DefaultPort}";
            LoadPortForwards();
            SyncSshState();

            // 断线 / 重连发生在后台线程，这里统一转回 UI 线程刷新界面。
            DataClient.SshStateChanged -= OnSshStateChanged;
            DataClient.SshStateChanged += OnSshStateChanged;

            var login = RegistryConfigManager.GetLatestLogin();
            if (login == null)
            {
                Model.SshForward.StatusText = "未找到登录信息，请先登录客户端";
            }
        }
        catch (Exception ex)
        {
            DataClient?.AlertNotificationMsg(NotificationType.Error, $"SSH 页面初始化失败：{ex.Message}", ex);
        }
    }

    /// <summary>
    /// 释放事件订阅，避免页面重复初始化时重复注册。
    /// </summary>
    public void Release()
    {
        if (DataClient != null)
        {
            DataClient.SshStateChanged -= OnSshStateChanged;
        }
    }

    private void OnSshStateChanged(bool connected)
    {
        if (Dispatcher.UIThread.CheckAccess())
        {
            SyncSshState();
        }
        else
        {
            Dispatcher.UIThread.Post(SyncSshState);
        }
    }

    /// <summary>
    /// 用数据层状态刷新界面展示。
    /// </summary>
    private void SyncSshState()
    {
        var connected = DataClient.SshState;
        Model.SshForward.IsConnected = connected;
        Model.SshForward.StatusText = connected ? "已连接" : "未连接";
        RefreshPortStatus();
    }

    #endregion

    #region 连接管理

    /// <summary>
    /// 连接 SSH：先取 MFA，再建立连接。整个流程在后台线程执行，避免界面卡死。
    /// </summary>
    public void ConnectSsh()
    {
        if (DataClient == null)
        {
            return;
        }

        if (DataClient.SshState)
        {
            DataClient.AlertNotificationMsg(NotificationType.Information, "SSH 已处于连接状态。");
            return;
        }

        var login = RegistryConfigManager.GetLatestLogin();
        if (login == null || string.IsNullOrWhiteSpace(login.Token))
        {
            DataClient.AlertNotificationMsg(NotificationType.Error,
                "注册表中未找到有效登录信息（JWT Token 为空），请先登录 Sensor 客户端。");
            return;
        }

        Model.SshForward.StatusText = "正在获取 MFA 并连接...";

        _ = Task.Run(() =>
        {
            try
            {
                var mfa = DataClient.RequestMfaCode();
                Model.SshForward.MfaCode = mfa;

                var config = new SshProxyConfig
                {
                    Username = login.Phone,
                    // 每次重连都重新申请 MFA，避免动态码过期导致重连失败。
                    GetPassword = () => DataClient.RequestMfaCode()
                };

                DataClient.InitSshProxy(config);

                Dispatcher.UIThread.Post(() =>
                {
                    SyncSshState();
                    DataClient.AlertNotificationMsg(NotificationType.Success, $"SSH 已连接：{login.Phone}");
                });
            }
            catch (Exception ex)
            {
                Dispatcher.UIThread.Post(() =>
                {
                    Model.SshForward.IsConnected = false;
                    Model.SshForward.StatusText = "连接失败";
                    DataClient.AlertNotificationMsg(NotificationType.Error, $"SSH 连接失败：{ex.Message}", ex);
                });
            }
        });
    }

    /// <summary>
    /// 断开 SSH 连接，同时停止所有正在运行的转发。
    /// </summary>
    public void DisconnectSsh()
    {
        if (DataClient == null)
        {
            return;
        }

        _ = Task.Run(() =>
        {
            try
            {
                DataClient.DisconnectSsh();

                Dispatcher.UIThread.Post(() =>
                {
                    foreach (var port in Model.SshForward.PortForward)
                    {
                        port.Remark = "已停止";
                    }

                    SyncSshState();
                    DataClient.AlertNotificationMsg(NotificationType.Information, "SSH 已断开。");
                });
            }
            catch (Exception ex)
            {
                Dispatcher.UIThread.Post(() =>
                    DataClient.AlertNotificationMsg(NotificationType.Error, $"断开 SSH 失败：{ex.Message}", ex));
            }
        });
    }

    /// <summary>
    /// 重新获取一次 MFA 动态码，仅用于界面核对（正式登录时会在连接流程内部自动获取）。
    /// </summary>
    public void RefreshMfaCode()
    {
        if (DataClient == null)
        {
            return;
        }

        _ = Task.Run(() =>
        {
            try
            {
                var mfa = DataClient.RequestMfaCode();
                Model.SshForward.MfaCode = mfa;
            }
            catch (Exception ex)
            {
                Dispatcher.UIThread.Post(() =>
                    DataClient.AlertNotificationMsg(NotificationType.Error, $"获取 MFA 失败：{ex.Message}", ex));
            }
        });
    }

    /// <summary>
    /// 把界面上展示的 MFA 动态码复制到系统剪贴板，方便粘贴到其它系统完成登录。
    /// </summary>
    public void CopyMfaCode()
    {
        var code = Model.SshForward.MfaCode;

        // 尚未获取动态码时界面显示占位符「-」，此时复制没有意义，直接提示用户先刷新。
        if (string.IsNullOrWhiteSpace(code) || code == "-")
        {
            DataClient?.AlertNotificationMsg(NotificationType.Warning, "暂无 MFA 动态码，请先点击「刷新动态码」。");
            return;
        }

        var clipboard = GlobalSingletonHelper.TopLevel?.Clipboard;
        if (clipboard == null)
        {
            DataClient?.AlertNotificationMsg(NotificationType.Error, "系统剪贴板不可用，复制 MFA 动态码失败。");
            return;
        }

        _ = CopyTextToClipboardAsync(clipboard, code);
    }

    /// <summary>
    /// 异步写入剪贴板，并在完成后给出结果提示。
    /// </summary>
    /// <param name="clipboard">目标系统剪贴板。</param>
    /// <param name="text">待复制的文本。</param>
    private async Task CopyTextToClipboardAsync(IClipboard clipboard, string text)
    {
        try
        {
            await clipboard.SetTextAsync(text);
            DataClient?.AlertNotificationMsg(NotificationType.Success, "MFA 动态码已复制。");
        }
        catch (Exception ex)
        {
            DataClient?.AlertNotificationMsg(NotificationType.Error, $"复制 MFA 动态码失败：{ex.Message}", ex);
        }
    }

    #endregion

    #region 端口配置

    /// <summary>
    /// 载入端口转发配置：存在保存记录时完全以注册表内容为准，
    /// 仅在从未成功保存过时回退到默认常用端口，避免新增或删除结果被基线覆盖。
    /// </summary>
    private void LoadPortForwards()
    {
        var saved = RegistryConfigManager.LoadPortForwards();
        var ports = saved != null
            ? saved.ToList()
            : new List<PortForwardModel>
            {
                // 基线取自参考客户端的默认转发端口，保证首次使用即可看到常用项。
                new() { LocalPort = 3306, RemotePort = 3306, Remark = "未启动" },
                new() { LocalPort = 27017, RemotePort = 27017, Remark = "未启动" },
                new() { LocalPort = 30002, RemotePort = 30002, Remark = "未启动" },
                new() { LocalPort = 28003, RemotePort = 28003, Remark = "未启动" }
            };

        Model.SshForward.PortForward = new ObservableCollection<PortForwardModel>(ports);
        RefreshPortStatus();
    }

    /// <summary>
    /// 新增一条端口转发配置，并立即自动写回注册表。
    /// </summary>
    public void AddPortForward()
    {
        if (DataClient == null)
        {
            return;
        }

        if (!TryParsePort(InputLocalPort, out var localPort))
        {
            DataClient.AlertNotificationMsg(NotificationType.Warning, "本地端口必须是 1-65535 之间的整数。");
            return;
        }

        if (!TryParsePort(InputRemotePort, out var remotePort))
        {
            DataClient.AlertNotificationMsg(NotificationType.Warning, "目标端口必须是 1-65535 之间的整数。");
            return;
        }

        if (Model.SshForward.PortForward.Any(p => p.LocalPort == localPort))
        {
            DataClient.AlertNotificationMsg(NotificationType.Warning, $"本地端口 {localPort} 已存在配置，请先修改或删除。");
            return;
        }

        var host = string.IsNullOrWhiteSpace(InputTargetHost) ? "127.0.0.1" : InputTargetHost.Trim();

        Model.SshForward.PortForward.Add(new PortForwardModel
        {
            LocalPort = localPort,
            RemotePort = remotePort,
            TargetHost = host,
            Remark = "未启动"
        });

        var saved = SavePortForwardsCore();
        DataClient.AlertNotificationMsg(NotificationType.Success,
            saved
                ? $"已添加并保存端口配置：{localPort} → {host}:{remotePort}"
                : $"已添加端口配置：{localPort} → {host}:{remotePort}");
    }

    /// <summary>
    /// 删除一条端口配置；若该端口正在转发会先停止转发。
    /// </summary>
    /// <param name="sshPort">DataGrid 行绑定的 <see cref="PortForwardModel"/>。</param>
    public void RemovePortConfig(object? sshPort)
    {
        if (sshPort is not PortForwardModel port || DataClient == null)
        {
            return;
        }

        _ = Task.Run(() =>
        {
            try
            {
                DataClient.RemoveForwardPort(port.LocalPort);
            }
            catch (Exception ex)
            {
                DataClient.AlertNotificationMsg(NotificationType.Warning, $"停止端口 {port.LocalPort} 时出错：{ex.Message}");
            }

            Dispatcher.UIThread.Post(() =>
            {
                Model.SshForward.PortForward.Remove(port);
                SavePortForwardsCore();
                DataClient.AlertNotificationMsg(NotificationType.Information, $"已删除端口配置 {port.LocalPort}。");
            });
        });
    }

    /// <summary>
    /// 供界面事件调用：行内编辑结束后立即自动保存端口配置。
    /// </summary>
    public void SavePortForwardsAutomatically()
    {
        SavePortForwardsCore();
    }

    /// <summary>
    /// 把当前端口配置写回注册表（与 Sensor_WorkHelper 共用同一存储位置）。
    /// 新增、删除、编辑和启动转发时自动调用，无需用户单独点击保存。
    /// </summary>
    /// <returns>保存成功返回 true；未找到登录配置或写入失败返回 false。</returns>
    private bool SavePortForwardsCore()
    {
        try
        {
            // 注册表里没有登录记录时无法定位到具体账号节点，这里明确提示而不是静默失败。
            var saved = RegistryConfigManager.SavePortForwards(Model.SshForward.PortForward.ToList());
            if (!saved)
            {
                // 每次端口操作都会触发保存，用周期提示避免同一警告反复弹出。
                DataClient?.AlertNotificationPeriodically("port-config-not-persisted", NotificationType.Warning,
                    "未找到注册表中的登录配置，端口配置仅对本次运行有效。", TimeSpan.FromMinutes(1));
            }

            return saved;
        }
        catch (Exception ex)
        {
            DataClient?.AlertNotificationPeriodically("port-config-save-failed", NotificationType.Warning,
                $"保存端口配置失败：{ex.Message}", TimeSpan.FromMinutes(1));
            return false;
        }
    }

    #endregion

    #region 端口转发

    /// <summary>
    /// 打开（或重启）指定行的端口转发。
    /// </summary>
    /// <param name="sshPort">DataGrid 行绑定的 <see cref="PortForwardModel"/>。</param>
    public void PortForwardOpen(object? sshPort)
    {
        if (sshPort is not PortForwardModel port || DataClient == null)
        {
            return;
        }

        if (!ValidatePortRow(port))
        {
            return;
        }

        if (!DataClient.SshState)
        {
            port.Remark = "未连接";
            DataClient.AlertNotificationMsg(NotificationType.Warning, "请先点击「连接 SSH」建立隧道，再启动端口转发。");
            return;
        }

        port.Remark = "启动中...";

        _ = Task.Run(() =>
        {
            try
            {
                DataClient.AddForwardPort(port.LocalPort, port.TargetAddress);
                port.Remark = "正在转发...";
                DataClient.AlertNotificationMsg(NotificationType.Success,
                    $"端口 {port.LocalPort} → {port.TargetAddress} 转发已启动。");
                SavePortForwardsCore();
            }
            catch (Exception ex)
            {
                port.Remark = "启动失败";
                DataClient.AlertNotificationMsg(NotificationType.Error,
                    $"端口 {port.LocalPort} 转发启动失败：{ex.Message}", ex);
            }
        });
    }

    /// <summary>
    /// 关闭指定行的端口转发。
    /// </summary>
    /// <param name="sshPort">DataGrid 行绑定的 <see cref="PortForwardModel"/>。</param>
    public void PortForwardClose(object? sshPort)
    {
        if (sshPort is not PortForwardModel port || DataClient == null)
        {
            return;
        }

        _ = Task.Run(() =>
        {
            try
            {
                var removed = DataClient.RemoveForwardPort(port.LocalPort);
                port.Remark = removed ? "已停止" : "未启动";
                DataClient.AlertNotificationMsg(
                    removed ? NotificationType.Information : NotificationType.Warning,
                    removed ? $"端口 {port.LocalPort} 转发已停止。" : $"端口 {port.LocalPort} 当前未在转发。");
            }
            catch (Exception ex)
            {
                port.Remark = "停止失败";
                DataClient.AlertNotificationMsg(NotificationType.Error, $"停止端口转发失败：{ex.Message}", ex);
            }
        });
    }

    /// <summary>
    /// 停止全部端口转发（保留配置行，可再次单独启动）。
    /// </summary>
    public void StopAllForwards()
    {
        if (DataClient == null)
        {
            return;
        }

        _ = Task.Run(() =>
        {
            try
            {
                DataClient.StopAllForwards();

                Dispatcher.UIThread.Post(() =>
                {
                    foreach (var port in Model.SshForward.PortForward)
                    {
                        port.Remark = "已停止";
                    }

                    DataClient.AlertNotificationMsg(NotificationType.Information, "已停止全部端口转发。");
                });
            }
            catch (Exception ex)
            {
                DataClient.AlertNotificationMsg(NotificationType.Error, $"停止全部转发失败：{ex.Message}", ex);
            }
        });
    }

    /// <summary>
    /// 按数据层的真实状态刷新列表中的转发状态文本。
    /// </summary>
    public void RefreshPortStatus()
    {
        try
        {
            foreach (var port in Model.SshForward.PortForward)
            {
                port.Remark = DataClient.GetPortStatusDescription(port.LocalPort);
            }
        }
        catch (Exception ex)
        {
            DataClient?.AlertNotificationMsg(NotificationType.Warning, $"刷新端口状态失败：{ex.Message}");
        }
    }

    /// <summary>
    /// 在浏览器中打开本地转发地址。
    /// </summary>
    /// <param name="sshPort">DataGrid 行绑定的 <see cref="PortForwardModel"/>。</param>
    public void BrowserOpen(object? sshPort)
    {
        if (sshPort is not PortForwardModel port || DataClient == null)
        {
            return;
        }

        var url = $"http://localhost:{port.LocalPort}/login";

        try
        {
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            }
            else if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
            {
                Process.Start("xdg-open", url);
            }
            else if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
            {
                Process.Start("open", url);
            }
        }
        catch (Exception ex)
        {
            DataClient.AlertNotificationMsg(NotificationType.Error, $"打开浏览器失败：{ex.Message}", ex);
        }
    }

    /// <summary>
    /// 校验单行配置的端口是否合法，非法时直接在界面上标记原因。
    /// </summary>
    private bool ValidatePortRow(PortForwardModel port)
    {
        if (port.LocalPort == 0 || port.LocalPort > 65535)
        {
            port.Remark = "本地端口非法";
            DataClient?.AlertNotificationMsg(NotificationType.Warning, "本地端口必须在 1-65535 之间。");
            return false;
        }

        if (port.RemotePort == 0 || port.RemotePort > 65535)
        {
            port.Remark = "目标端口非法";
            DataClient?.AlertNotificationMsg(NotificationType.Warning, "目标端口必须在 1-65535 之间。");
            return false;
        }

        return true;
    }

    /// <summary>
    /// 解析端口文本，要求落在 1-65535 区间。
    /// </summary>
    private static bool TryParsePort(string? text, out uint port)
    {
        port = 0;
        return uint.TryParse(text?.Trim(), out port) && port > 0 && port <= 65535;
    }

    #endregion

    #region 常量

    /// <summary>
    /// 默认 SSH 服务端地址，与 Sensor_WorkHelper 客户端一致。
    /// </summary>
    private const string DefaultHost = "api-v2.sensor-smart.cn";

    /// <summary>
    /// 默认 SSH 服务端端口。
    /// </summary>
    private const int DefaultPort = 22023;

    #endregion
}
