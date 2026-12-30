using System;

namespace JaSeq.DataTemplate;

/// <summary>
/// SSH 代理连接配置。
/// </summary>
public class SshProxyConfig
{
    /// <summary>
    /// SSH 服务端地址，默认指向公司中转服务器。
    /// </summary>
    public string Host { get; set; } = "api-v2.sensor-smart.cn";

    /// <summary>
    /// SSH 服务端端口。
    /// </summary>
    public int Port { get; set; } = 22023;

    /// <summary>
    /// SSH 登录用户名，通常为登录手机号。
    /// </summary>
    public string Username { get; set; } = string.Empty;

    /// <summary>
    /// 密码提供器。每次重连都会重新调用，用于获取最新的 MFA 动态码。
    /// </summary>
    public Func<string>? GetPassword { get; set; }

    /// <summary>
    /// 心跳检测间隔（秒），同时决定断线自动重连的探测周期。
    /// </summary>
    public int HeartbeatInterval { get; set; } = 30;

    /// <summary>
    /// 断线后是否自动重连。
    /// </summary>
    public bool AutoReconnect { get; set; } = true;
}
