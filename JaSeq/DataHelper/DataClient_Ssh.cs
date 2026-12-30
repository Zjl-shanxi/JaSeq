using Avalonia.Controls.Notifications;

using JaSeq.Common;
using JaSeq.DataTemplate;

using Renci.SshNet;
using Renci.SshNet.Common;

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Timers;

namespace JaSeq.DataHelper;

/// <summary>
/// SSH 代理（本地端口转发）能力。
/// 连接凭据来自注册表：先读 JWT Token，再用 Token 向服务器换取 MFA 动态码，最后以「手机号 + MFA」登录 SSH。
/// </summary>
public partial class DataClient
{
    /// <summary>
    /// MFA 接口方法名，按顺序尝试：先钉钉体系，再大军体系。
    /// </summary>
    private static readonly string[] MfaMethods = { "Ding_GetMFACode", "Dajun_GetMFACode" };

    /// <summary>
    /// 保护 SSH 连接、转发集合与配置的同步锁。
    /// </summary>
    private readonly object _sshLock = new();

    /// <summary>
    /// 当前已启动的本地转发，键为本地端口。
    /// </summary>
    private readonly ConcurrentDictionary<uint, ForwardedPortLocal> _forwardList = new();

    /// <summary>
    /// 期望保持的转发集合（本地端口 → 目标地址），断线重连后据此恢复。
    /// </summary>
    private readonly Dictionary<uint, string> _desiredForwards = new();

    private SshClient? _sshClient;
    private SshProxyConfig? _proxyConfig;
    private Timer? _heartbeatTimer;

    /// <summary>
    /// SSH 连接状态变化通知，参数为当前是否已连接。
    /// 可能在后台线程触发，订阅方如需更新界面请自行切回 UI 线程。
    /// </summary>
    public event Action<bool>? SshStateChanged;

    /// <summary>
    /// SSH 是否已连接。
    /// </summary>
    public bool SshState => _sshClient?.IsConnected ?? false;

    /// <summary>
    /// 最近一次成功获取的 MFA 动态码，仅供界面展示。
    /// </summary>
    public string LastMfaCode { get; private set; } = string.Empty;

    /// <summary>
    /// 当前 SSH 登录用户名（即注册表中的登录手机号）。
    /// </summary>
    public string SshUsername => _proxyConfig?.Username ?? string.Empty;

    #region MFA 获取

    /// <summary>
    /// 读取注册表中的 JWT Token，向服务器换取一次 MFA 动态码。
    /// </summary>
    /// <returns>去除首尾引号后的 MFA 动态码。</returns>
    /// <exception cref="InvalidOperationException">注册表无有效 Token，或所有 MFA 接口调用失败时抛出。</exception>
    public string RequestMfaCode()
    {
        var login = RegistryConfigManager.GetLatestLogin();
        if (login == null || string.IsNullOrWhiteSpace(login.Token))
        {
            throw new InvalidOperationException("注册表中未找到有效登录信息（Token 为空），请先登录客户端。");
        }

        // 基类会把该 Token 填入每个 RPC 请求，服务端据此校验身份。
        // gRPC 端点已在 DataClient_Base 构造函数中统一设置。
        setJwtTokenString(login.Token);

        Exception? lastError = null;

        foreach (var method in MfaMethods)
        {
            try
            {
                queryOnce<string, string>(method, string.Empty, out string code);
                if (!string.IsNullOrWhiteSpace(code))
                {
                    // 服务端返回的可能是带引号的 JSON 字符串，统一去掉引号。
                    LastMfaCode = code.Trim().Trim('"').Trim();
                    return LastMfaCode;
                }

                lastError = new InvalidOperationException($"接口 {method} 未返回 MFA 动态码。");
            }
            catch (Exception ex)
            {
                // 换下一个体系的接口继续尝试。
                lastError = ex;
            }
        }

        throw new InvalidOperationException(
            $"获取 MFA 动态码失败{(lastError == null ? "。" : "：" + lastError.Message)}", lastError);
    }

    #endregion

    #region 连接管理

    /// <summary>
    /// 初始化 SSH 代理并立即建立连接，同时启动心跳。
    /// </summary>
    /// <param name="config">代理配置，其中 GetPassword 每次重连都会被调用以取得最新 MFA。</param>
    /// <exception cref="ArgumentNullException">config 为 null。</exception>
    /// <exception cref="InvalidOperationException">密码为空或连接失败时抛出。</exception>
    public void InitSshProxy(SshProxyConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);

        lock (_sshLock)
        {
            _proxyConfig = config;
            ConnectSshCore();
            StartHeartbeatCore();
        }

        SshStateChanged?.Invoke(SshState);
    }

    /// <summary>
    /// 主动断开 SSH 连接，并停止所有端口转发（保留配置，便于下次一键恢复）。
    /// </summary>
    public void DisconnectSsh()
    {
        lock (_sshLock)
        {
            StopHeartbeatCore();
            DisposeSshCore();
        }

        SshStateChanged?.Invoke(false);
    }

    /// <summary>
    /// 释放 SSH 资源，退出程序时调用。
    /// </summary>
    public void DisposeSsh()
    {
        lock (_sshLock)
        {
            StopHeartbeatCore();
            _desiredForwards.Clear();
            DisposeSshCore();
        }

        SshStateChanged?.Invoke(false);
    }

    /// <summary>
    /// 在已持有 <see cref="_sshLock"/> 的前提下建立连接并恢复期望的转发。
    /// </summary>
    private void ConnectSshCore()
    {
        if (_proxyConfig == null)
        {
            throw new InvalidOperationException("SSH 代理配置未初始化。");
        }

        // 先清理旧连接，避免本地端口被上一次的监听占用。
        DisposeSshCore();

        var password = _proxyConfig.GetPassword?.Invoke();
        if (string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException("SSH 密码（MFA 动态码）为空。");
        }

        // 部分服务器只开放 keyboard-interactive，两种认证方式同时提供以提升兼容性。
        var keyboardAuth = new KeyboardInteractiveAuthenticationMethod(_proxyConfig.Username);
        keyboardAuth.AuthenticationPrompt += (_, e) =>
        {
            foreach (var prompt in e.Prompts)
            {
                prompt.Response = password;
            }
        };

        var connectionInfo = new ConnectionInfo(
            _proxyConfig.Host,
            _proxyConfig.Port,
            _proxyConfig.Username,
            new PasswordAuthenticationMethod(_proxyConfig.Username, password),
            keyboardAuth)
        {
            Timeout = TimeSpan.FromSeconds(20)
        };

        var client = new SshClient(connectionInfo);
        client.ErrorOccurred += OnSshErrorOccurred;

        try
        {
            client.Connect();
        }
        catch
        {
            client.ErrorOccurred -= OnSshErrorOccurred;
            client.Dispose();
            throw;
        }

        if (!client.IsConnected)
        {
            client.ErrorOccurred -= OnSshErrorOccurred;
            client.Dispose();
            throw new InvalidOperationException("SSH 连接未能建立。");
        }

        _sshClient = client;

        // 重连后把之前处于转发状态的端口重新拉起。
        RestoreForwardsCore();
    }

    /// <summary>
    /// 关闭 SSH 客户端并释放所有活动转发，保留期望转发配置供重连恢复。
    /// </summary>
    private void DisposeSshCore()
    {
        foreach (var localPort in _forwardList.Keys.ToList())
        {
            StopForwardCore(localPort);
        }

        if (_sshClient != null)
        {
            try
            {
                _sshClient.ErrorOccurred -= OnSshErrorOccurred;
                if (_sshClient.IsConnected)
                {
                    _sshClient.Disconnect();
                }
            }
            catch
            {
                // 断开阶段的异常无需处理，对象随后即被释放。
            }
            finally
            {
                _sshClient.Dispose();
                _sshClient = null;
            }
        }
    }

    /// <summary>
    /// SSH 通道异常回调，仅用于提示用户。
    /// </summary>
    private void OnSshErrorOccurred(object? sender, ExceptionEventArgs e)
    {
        AlertNotificationMsg(NotificationType.Warning, $"SSH 通道异常：{e.Exception.Message}");
    }

    #endregion

    #region 心跳与自动重连

    /// <summary>
    /// 启动心跳定时器（调用方需持有 <see cref="_sshLock"/>）。
    /// </summary>
    private void StartHeartbeatCore()
    {
        if (_proxyConfig == null)
        {
            return;
        }

        StopHeartbeatCore();

        _heartbeatTimer = new Timer(Math.Max(5, _proxyConfig.HeartbeatInterval) * 1000.0)
        {
            AutoReset = true
        };
        _heartbeatTimer.Elapsed += HeartbeatCheck;
        _heartbeatTimer.Start();
    }

    /// <summary>
    /// 停止并释放心跳定时器。
    /// </summary>
    private void StopHeartbeatCore()
    {
        if (_heartbeatTimer == null)
        {
            return;
        }

        _heartbeatTimer.Stop();
        _heartbeatTimer.Elapsed -= HeartbeatCheck;
        _heartbeatTimer.Dispose();
        _heartbeatTimer = null;
    }

    /// <summary>
    /// 心跳检测：连接存活时修复掉线的转发，连接断开时按配置自动重连。
    /// </summary>
    private void HeartbeatCheck(object? sender, ElapsedEventArgs e)
    {
        // 定时器线程可能与界面的连接/断开操作并发，必须持有同一把锁。
        lock (_sshLock)
        {
            if (_proxyConfig == null)
            {
                return;
            }

            if (SshState)
            {
                foreach (var localPort in _forwardList.Keys.ToList())
                {
                    if (!_forwardList.TryGetValue(localPort, out var forward) || forward.IsStarted)
                    {
                        continue;
                    }

                    try
                    {
                        forward.Start();
                    }
                    catch (Exception ex)
                    {
                        // 心跳会按固定周期重试，同一端口每分钟只提示一次，避免通知区内堆积。
                        AlertNotificationPeriodically($"port-restore-{localPort}", NotificationType.Warning,
                            $"端口 {localPort} 转发恢复失败：{ex.Message}", TimeSpan.FromMinutes(1));
                    }
                }

                return;
            }

            if (!_proxyConfig.AutoReconnect)
            {
                return;
            }

            try
            {
                // 重连期间每次心跳都会走到这里，用周期提示避免反复弹出。
                AlertNotificationPeriodically("ssh-auto-reconnect", NotificationType.Warning,
                    "SSH 连接已断开，正在自动重连...", TimeSpan.FromMinutes(1));
                ConnectSshCore();
                StartHeartbeatCore();
                SshStateChanged?.Invoke(true);
            }
            catch (Exception ex)
            {
                AlertNotificationMsg(NotificationType.Error, $"SSH 自动重连失败：{ex.Message}", ex);
            }
        }
    }

    #endregion

    #region 端口转发

    /// <summary>
    /// 添加（或重启）一条本地端口转发。
    /// </summary>
    /// <param name="localPort">本地监听端口，范围 1-65535。</param>
    /// <param name="targetAddress">目标地址，格式为「主机:端口」，主机相对 SSH 服务端而言。</param>
    /// <exception cref="ArgumentOutOfRangeException">本地端口越界。</exception>
    /// <exception cref="FormatException">目标地址格式错误。</exception>
    /// <exception cref="InvalidOperationException">SSH 未连接。</exception>
    public void AddForwardPort(uint localPort, string targetAddress)
    {
        if (localPort == 0 || localPort > 65535)
        {
            throw new ArgumentOutOfRangeException(nameof(localPort), "本地端口必须在 1-65535 之间。");
        }

        lock (_sshLock)
        {
            if (_sshClient == null || !_sshClient.IsConnected)
            {
                throw new InvalidOperationException("SSH 未连接，无法添加端口转发。");
            }

            // 记录期望状态，断线重连后自动恢复。
            _desiredForwards[localPort] = targetAddress;
            StartForwardCore(localPort, targetAddress);
        }

        SshStateChanged?.Invoke(SshState);
    }

    /// <summary>
    /// 停止并移除指定本地端口的转发（同时从期望集合中删除，重连后不再恢复）。
    /// </summary>
    /// <param name="localPort">本地端口。</param>
    /// <returns>该端口此前存在活动转发返回 true。</returns>
    public bool RemoveForwardPort(uint localPort)
    {
        bool wasRunning;

        lock (_sshLock)
        {
            _desiredForwards.Remove(localPort);
            wasRunning = _forwardList.ContainsKey(localPort);
            StopForwardCore(localPort);
        }

        SshStateChanged?.Invoke(SshState);
        return wasRunning;
    }

    /// <summary>
    /// 停止全部端口转发。
    /// </summary>
    /// <param name="clearDesired">为 true 时连期望集合一并清空，重连后不会恢复。</param>
    public void StopAllForwards(bool clearDesired = true)
    {
        lock (_sshLock)
        {
            foreach (var localPort in _forwardList.Keys.ToList())
            {
                StopForwardCore(localPort);
            }

            if (clearDesired)
            {
                _desiredForwards.Clear();
            }
        }

        SshStateChanged?.Invoke(SshState);
    }

    /// <summary>
    /// 判断指定本地端口是否正在转发。
    /// </summary>
    /// <param name="localPort">本地端口。</param>
    public bool IsPortForwarding(uint localPort)
    {
        lock (_sshLock)
        {
            return _forwardList.TryGetValue(localPort, out var forward) && forward.IsStarted;
        }
    }

    /// <summary>
    /// 获取全部活动转发端口的状态快照。
    /// </summary>
    /// <returns>键为本地端口，值为是否正在转发。</returns>
    public Dictionary<uint, bool> GetPortForwardStatus()
    {
        lock (_sshLock)
        {
            return _forwardList.ToDictionary(item => item.Key, item => item.Value.IsStarted);
        }
    }

    /// <summary>
    /// 获取指定本地端口的状态描述文本。
    /// </summary>
    /// <param name="localPort">本地端口。</param>
    public string GetPortStatusDescription(uint localPort)
    {
        lock (_sshLock)
        {
            if (!_forwardList.TryGetValue(localPort, out var forward))
            {
                return "未启动";
            }

            return forward.IsStarted ? "正在转发..." : "已停止";
        }
    }

    /// <summary>
    /// 按期望集合重建所有转发（调用方需持有 <see cref="_sshLock"/>）。
    /// </summary>
    private void RestoreForwardsCore()
    {
        foreach (var item in _desiredForwards.ToList())
        {
            try
            {
                StartForwardCore(item.Key, item.Value);
            }
            catch (Exception ex)
            {
                AlertNotificationMsg(NotificationType.Error, $"端口 {item.Key} 恢复转发失败：{ex.Message}", ex);
            }
        }
    }

    /// <summary>
    /// 启动单条转发（调用方需持有 <see cref="_sshLock"/>）。
    /// </summary>
    private void StartForwardCore(uint localPort, string targetAddress)
    {
        var (targetHost, targetPort) = ParseTargetAddress(targetAddress);

        // 同一本地端口只能存在一条转发，先清理旧的。
        StopForwardCore(localPort);

        var forward = new ForwardedPortLocal(IPAddress.Loopback.ToString(), localPort, targetHost, targetPort);
        _sshClient!.AddForwardedPort(forward);
        forward.Start();
        _forwardList[localPort] = forward;
    }

    /// <summary>
    /// 停止并释放单条转发（调用方需持有 <see cref="_sshLock"/>）。
    /// </summary>
    private void StopForwardCore(uint localPort)
    {
        if (!_forwardList.TryRemove(localPort, out var forward))
        {
            return;
        }

        try
        {
            if (forward.IsStarted)
            {
                forward.Stop();
            }

            if (_sshClient != null && _sshClient.IsConnected)
            {
                _sshClient.RemoveForwardedPort(forward);
            }
        }
        catch
        {
            // 连接已断开时停止转发会抛异常，这里只需保证资源被释放。
        }
        finally
        {
            forward.Dispose();
        }
    }

    /// <summary>
    /// 解析「主机:端口」形式的目标地址。
    /// </summary>
    /// <param name="targetAddress">目标地址文本。</param>
    /// <returns>目标主机与目标端口。</returns>
    /// <exception cref="FormatException">格式不合法时抛出。</exception>
    private static (string Host, uint Port) ParseTargetAddress(string targetAddress)
    {
        if (string.IsNullOrWhiteSpace(targetAddress))
        {
            throw new FormatException("目标地址不能为空。");
        }

        // 目标主机通常是 IPv4 或域名，这里按最后一个冒号切分以兼容 "host:port" 写法。
        var index = targetAddress.LastIndexOf(':');
        if (index <= 0 || index == targetAddress.Length - 1)
        {
            throw new FormatException($"目标地址应为「主机:端口」，当前为 {targetAddress}。");
        }

        var host = targetAddress[..index].Trim();
        var portText = targetAddress[(index + 1)..].Trim();

        if (!uint.TryParse(portText, out var port) || port == 0 || port > 65535)
        {
            throw new FormatException($"目标端口不合法：{portText}。");
        }

        return (host, port);
    }

    #endregion
}
