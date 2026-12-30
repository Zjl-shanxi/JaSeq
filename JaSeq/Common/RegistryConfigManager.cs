using JaSeq.Models;

using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace JaSeq.Common;

/// <summary>
/// 注册表登录配置访问器。
/// 与 Sensor_WorkHelper 客户端共用同一存储位置：HKEY_CURRENT_USER\Software\Sensor\SensorWorkHelp，
/// 值名固定为 SensorAppConfig（JSON：新版本为数组，旧版本为单个对象）。
/// 由于另一个客户端会在此对象里保存本程序不认识的字段（如 SystemInfo、IsShowVersionMsg），
/// 这里统一使用 JObject 做局部更新，避免整份重写导致对方数据丢失。
/// </summary>
public static class RegistryConfigManager
{
    /// <summary>
    /// 配置所在的注册表子键路径（相对 HKEY_CURRENT_USER）。
    /// </summary>
    private const string SubKeyPath = @"Software\Sensor\SensorWorkHelp";

    /// <summary>
    /// 配置值名称，与参考项目保持一致。
    /// </summary>
    private const string ConfigValueName = "SensorAppConfig";

    /// <summary>
    /// 端口转发列表在配置对象中的属性名。
    /// </summary>
    private const string PortForwardProperty = "PortForward";

    /// <summary>
    /// 中国大陆手机号格式，用于优先挑选可用于 SSH 登录的账号。
    /// </summary>
    private static readonly Regex MobilePhoneRegex = new(@"^1[3-9]\d{9}$", RegexOptions.Compiled);

    /// <summary>
    /// 读取最近一次有效登录信息（要求 Token 非空）。
    /// </summary>
    /// <returns>找不到有效配置时返回 null。</returns>
    public static RegistryLoginInfo? GetLatestLogin()
    {
        try
        {
            var array = ReadConfigArray();
            return FindLatestLoginObject(array, out var login) ? login : null;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// 从注册表读取最近一次登录账号保存的端口转发配置。
    /// </summary>
    /// <returns>
    /// 存在 PortForward 保存记录时返回保存的列表（可能为空集合，表示用户清空了配置）；
    /// 从未保存过或读取失败时返回 null，由调用方决定是否回退到默认配置。
    /// </returns>
    public static IReadOnlyList<PortForwardModel>? LoadPortForwards()
    {
        try
        {
            var array = ReadConfigArray();
            if (!FindLatestLoginObject(array, out _, out var configObject) || configObject == null)
            {
                return null;
            }

            if (GetValue(configObject, PortForwardProperty) is not JArray ports)
            {
                return null;
            }

            var result = new List<PortForwardModel>();
            foreach (var item in ports.OfType<JObject>())
            {
                var localPort = GetUInt32(item, "LocalPort");
                var remotePort = GetUInt32(item, "RemotePort");
                if (localPort == 0 || remotePort == 0)
                {
                    // 端口非法（0 或缺失）的脏数据直接跳过，避免生成无法启动的转发。
                    continue;
                }

                if (result.Any(p => p.LocalPort == localPort))
                {
                    // 同一本地端口只保留第一条，防止历史脏数据生成重复行。
                    continue;
                }

                result.Add(new PortForwardModel
                {
                    LocalPort = localPort,
                    RemotePort = remotePort,
                    TargetHost = GetValue(item, "TargetHost")?.ToString() is { Length: > 0 } host ? host : "127.0.0.1",
                    // 启动状态不跨进程持久化，下次打开一律重新从"未启动"开始。
                    Remark = "未启动"
                });
            }

            return result;
        }
        catch
        {
            // 注册表不可用（如非 Windows 平台）时按无配置处理。
            return null;
        }
    }

    /// <summary>
    /// 把端口转发配置写回最近一次登录账号对应的配置对象。
    /// </summary>
    /// <param name="ports">需要持久化的端口转发列表。</param>
    /// <returns>写入成功返回 true；找不到登录配置或发生异常返回 false。</returns>
    public static bool SavePortForwards(IEnumerable<PortForwardModel> ports)
    {
        try
        {
            var array = ReadConfigArray();
            if (!FindLatestLoginObject(array, out _, out var configObject) || configObject == null)
            {
                return false;
            }

            // 先删掉大小写不同的历史属性，避免出现两个 PortForward 节点。
            foreach (var property in configObject.Properties()
                         .Where(p => string.Equals(p.Name, PortForwardProperty, StringComparison.OrdinalIgnoreCase))
                         .ToList())
            {
                property.Remove();
            }

            var portArray = new JArray();
            foreach (var port in ports)
            {
                portArray.Add(new JObject
                {
                    ["LocalPort"] = port.LocalPort,
                    ["RemotePort"] = port.RemotePort,
                    ["TargetHost"] = port.TargetHost,
                    ["Remark"] = port.Remark
                });
            }

            configObject[PortForwardProperty] = portArray;

            using var key = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(SubKeyPath);
            key?.SetValue(ConfigValueName, array.ToString(Formatting.Indented), Microsoft.Win32.RegistryValueKind.String);
            return true;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// 读取注册表中的配置 JSON，并统一成 JArray 形式。
    /// </summary>
    private static JArray ReadConfigArray()
    {
        using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(SubKeyPath);
        if (key?.GetValue(ConfigValueName) is not string json || string.IsNullOrWhiteSpace(json))
        {
            return new JArray();
        }

        return JToken.Parse(json) switch
        {
            JArray array => array,
            // 旧版本只保存单个对象，这里包装成数组以便统一处理。
            JObject single => new JArray(single),
            _ => new JArray()
        };
    }

    /// <summary>
    /// 在配置数组中查找最近一次有效登录（Token 非空且登录时间最大）的记录。
    /// </summary>
    private static bool FindLatestLoginObject(JArray array, out RegistryLoginInfo login)
    {
        return FindLatestLoginObject(array, out login, out _);
    }

    /// <summary>
    /// 在配置数组中查找最近一次有效登录的记录，并输出其原始 JObject 以便局部修改。
    /// 由于 SSH 用户名直接使用手机号，优先挑选手机号格式合法的记录；
    /// 只有全部记录都不合法时（例如仅用演示账号登录过）才退化为按时间取最新。
    /// </summary>
    private static bool FindLatestLoginObject(JArray array, out RegistryLoginInfo login, out JObject? configObject)
    {
        return FindLatestLoginObjectCore(array, true, out login, out configObject)
            || FindLatestLoginObjectCore(array, false, out login, out configObject);
    }

    /// <summary>
    /// 按指定过滤条件在配置数组中查找最近一次有效登录。
    /// </summary>
    /// <param name="array">注册表中的配置数组。</param>
    /// <param name="requireMobilePhone">是否只接受手机号格式合法的记录。</param>
    /// <param name="login">找到的登录信息。</param>
    /// <param name="configObject">该登录对应的原始 JSON 对象，便于局部更新。</param>
    /// <returns>找到有效记录时返回 true。</returns>
    private static bool FindLatestLoginObjectCore(JArray array, bool requireMobilePhone, out RegistryLoginInfo login, out JObject? configObject)
    {
        login = new RegistryLoginInfo();
        configObject = null;

        var bestTime = DateTime.MinValue;

        foreach (var item in array.OfType<JObject>())
        {
            var token = GetValue(item, "Token")?.ToString();
            var phone = GetValue(item, "phone")?.ToString();
            if (string.IsNullOrWhiteSpace(token) || string.IsNullOrWhiteSpace(phone))
            {
                // 注销后 Token 会被清空，这类记录不能用于换取 MFA。
                continue;
            }

            if (requireMobilePhone && !MobilePhoneRegex.IsMatch(phone!))
            {
                // 演示账号（如 demo1001）不是合法手机号，无法作为 SSH 登录名。
                continue;
            }

            var lastLoginTime = GetValue(item, "LastLoginTime")?.ToObject<DateTime>() ?? DateTime.MinValue;
            if (configObject != null && lastLoginTime <= bestTime)
            {
                continue;
            }

            bestTime = lastLoginTime;
            configObject = item;
            login = new RegistryLoginInfo
            {
                Phone = phone,
                Token = token,
                DevId = GetValue(item, "devid")?.ToString() ?? string.Empty,
                DeskName = GetValue(item, "deskName")?.ToString() ?? string.Empty,
                LastLoginTime = lastLoginTime
            };
        }

        return configObject != null;
    }

    /// <summary>
    /// 按不区分大小写的方式读取属性值，兼容两个客户端的字段命名差异。
    /// </summary>
    private static JToken? GetValue(JObject obj, string name)
    {
        return obj.GetValue(name, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// 把属性值解析为非负整数，解析失败返回 0。
    /// </summary>
    private static uint GetUInt32(JObject obj, string name)
    {
        var token = GetValue(obj, name);
        if (token == null || token.Type == JTokenType.Null)
        {
            return 0;
        }

        return uint.TryParse(token.ToString(), out var value) ? value : 0;
    }
}
