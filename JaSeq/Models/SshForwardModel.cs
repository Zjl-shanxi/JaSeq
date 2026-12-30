using Avalonia.Threading;

using SensorAutoTestServiceStandard;

using System.Collections.ObjectModel;

namespace JaSeq.Models;

/// <summary>
/// SSH 代理页面数据节点：连接状态与端口转发列表。
/// </summary>
public class SshForwardModel : ATSModelBase
{
    private ObservableCollection<PortForwardModel> _portForward = new();

    /// <summary>
    /// 端口转发配置集合，界面 DataGrid 直接绑定该集合。
    /// </summary>
    public ObservableCollection<PortForwardModel> PortForward
    {
        get { return _portForward; }
        set
        {
            if (Dispatcher.UIThread != null && !Dispatcher.UIThread.CheckAccess())
            {
                Dispatcher.UIThread.Invoke(() => PortForward = value);
            }
            else
            {
                SetProperty(ref _portForward, value);
            }
        }
    }

    private bool _isConnected;

    /// <summary>
    /// SSH 是否已连接。
    /// </summary>
    public bool IsConnected
    {
        get { return _isConnected; }
        set
        {
            if (Dispatcher.UIThread != null && !Dispatcher.UIThread.CheckAccess())
            {
                Dispatcher.UIThread.Invoke(() => IsConnected = value);
            }
            else
            {
                SetProperty(ref _isConnected, value);
            }
        }
    }

    private string _statusText = "未连接";

    /// <summary>
    /// 连接状态描述文本，直接显示在页面顶部。
    /// </summary>
    public string StatusText
    {
        get { return _statusText; }
        set
        {
            if (Dispatcher.UIThread != null && !Dispatcher.UIThread.CheckAccess())
            {
                Dispatcher.UIThread.Invoke(() => StatusText = value);
            }
            else
            {
                SetProperty(ref _statusText, value);
            }
        }
    }

    private string _serverAddress = "-";

    /// <summary>
    /// 当前使用的 SSH 服务器地址（主机:端口）。
    /// </summary>
    public string ServerAddress
    {
        get { return _serverAddress; }
        set
        {
            if (Dispatcher.UIThread != null && !Dispatcher.UIThread.CheckAccess())
            {
                Dispatcher.UIThread.Invoke(() => ServerAddress = value);
            }
            else
            {
                SetProperty(ref _serverAddress, value);
            }
        }
    }

    private string _mfaCode = "-";

    /// <summary>
    /// 最近一次获取到的 MFA 动态码，仅供核对，不参与持久化。
    /// </summary>
    public string MfaCode
    {
        get { return _mfaCode; }
        set
        {
            if (Dispatcher.UIThread != null && !Dispatcher.UIThread.CheckAccess())
            {
                Dispatcher.UIThread.Invoke(() => MfaCode = value);
            }
            else
            {
                SetProperty(ref _mfaCode, value);
            }
        }
    }
}
