using JaSeq.Common;
using JaSeq.Models;

namespace JaSeq.ViewModels;

/// <summary>
/// 日志面板视图模型。
/// <para>面板不是导航页，只提供「清空」「展开/折叠」「日志开关」三个动作；日志数据本身统一放在
/// <see cref="LogPanelModel"/> 里，因此视图直接绑定 <c>Log.*</c>，这里不做转发。</para>
/// </summary>
public class LogPanelViewModel : ATSViewModelBaseV2<MainModel>
{
    /// <summary>
    /// 初始化日志面板视图模型并创建界面命令。
    /// </summary>
    public LogPanelViewModel()
    {
        ClearLogsCommand = new RelayCommand(ClearLogs);
        ToggleLogPanelCommand = new RelayCommand(ToggleLogPanel);
    }

    /// <summary>清空全部公共日志的命令。</summary>
    public RelayCommand ClearLogsCommand { get; }

    /// <summary>展开/折叠日志面板的命令。</summary>
    public RelayCommand ToggleLogPanelCommand { get; }

    /// <summary>
    /// 日志面板数据（与其它页面共享同一个 <see cref="MainModel"/> 实例）。
    /// </summary>
    public LogPanelModel Log => Model.Log;

    /// <summary>
    /// 清空全部公共日志。
    /// <para>走主视图模型的集中管理入口，保证「清空」和「新增」在同一处串行，
    /// 不会出现清空后旧日志又被后台线程的积压队列刷回来。</para>
    /// </summary>
    public void ClearLogs()
    {
        MainViewModel.Instance.ClearPublicLogs();
    }

    /// <summary>
    /// 切换日志面板的展开状态。
    /// </summary>
    public void ToggleLogPanel()
    {
        Model.Log.IsLogPanelExpanded = !Model.Log.IsLogPanelExpanded;
    }
}
