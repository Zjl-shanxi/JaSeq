using Avalonia.Threading;

using SensorAutoTestServiceStandard;

namespace JaSeq.Models;

/// <summary>
/// 单条端口转发配置。
/// 既是界面列表项，也是写入注册表的持久化载体（与 Sensor_WorkHelper 的 PortForward 节点兼容）。
/// </summary>
public class PortForwardModel : ATSModelBase
{
    private uint _localPort;

    /// <summary>
    /// 本地监听端口（客户端通过 127.0.0.1:该端口 访问远端服务）。
    /// </summary>
    public uint LocalPort
    {
        get { return _localPort; }
        set
        {
            if (Dispatcher.UIThread != null && !Dispatcher.UIThread.CheckAccess())
            {
                Dispatcher.UIThread.Invoke(() => LocalPort = value);
            }
            else
            {
                SetProperty(ref _localPort, value);
                OnPropertyChanged(nameof(TargetAddress));
            }
        }
    }

    private uint _remotePort;

    /// <summary>
    /// 目标端口（SSH 服务端所在网络内可以访问到的端口）。
    /// </summary>
    public uint RemotePort
    {
        get { return _remotePort; }
        set
        {
            if (Dispatcher.UIThread != null && !Dispatcher.UIThread.CheckAccess())
            {
                Dispatcher.UIThread.Invoke(() => RemotePort = value);
            }
            else
            {
                SetProperty(ref _remotePort, value);
                OnPropertyChanged(nameof(TargetAddress));
            }
        }
    }

    private string _targetHost = "127.0.0.1";

    /// <summary>
    /// 目标主机（相对 SSH 服务端而言），默认本机回环地址。
    /// </summary>
    public string TargetHost
    {
        get { return _targetHost; }
        set
        {
            if (Dispatcher.UIThread != null && !Dispatcher.UIThread.CheckAccess())
            {
                Dispatcher.UIThread.Invoke(() => TargetHost = value);
            }
            else
            {
                SetProperty(ref _targetHost, value);
                OnPropertyChanged(nameof(TargetAddress));
            }
        }
    }

    private string _remark = "未启动";

    /// <summary>
    /// 转发状态描述，取值："未启动" / "正在转发..." / "已停止" / 失败原因。
    /// </summary>
    public string Remark
    {
        get { return _remark; }
        set
        {
            if (Dispatcher.UIThread != null && !Dispatcher.UIThread.CheckAccess())
            {
                Dispatcher.UIThread.Invoke(() => Remark = value);
            }
            else
            {
                SetProperty(ref _remark, value);
            }
        }
    }

    /// <summary>
    /// 转发目标地址的展示形式，例如 127.0.0.1:3306。
    /// </summary>
    public string TargetAddress => $"{TargetHost}:{RemotePort}";
}
