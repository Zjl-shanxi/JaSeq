using System;

namespace JaSeq.Models;

/// <summary>
/// 从注册表读取到的登录信息快照。
/// 仅包含 SSH 代理所需的最小字段，避免把整份配置对象暴露给界面层。
/// </summary>
public class RegistryLoginInfo
{
    /// <summary>
    /// 登录手机号，同时作为 SSH 登录用户名。
    /// </summary>
    public string Phone { get; set; } = string.Empty;

    /// <summary>
    /// 设备标识，用于区分同一账号在不同机器上的配置。
    /// </summary>
    public string DevId { get; set; } = string.Empty;

    /// <summary>
    /// 计算机名称（登录时填写，可为空）。
    /// </summary>
    public string DeskName { get; set; } = string.Empty;

    /// <summary>
    /// JWT 登录令牌，用于向服务器换取 MFA 动态码。
    /// </summary>
    public string Token { get; set; } = string.Empty;

    /// <summary>
    /// 最近一次登录时间，用于在多条配置中挑选最新的一条。
    /// </summary>
    public DateTime LastLoginTime { get; set; }
}
