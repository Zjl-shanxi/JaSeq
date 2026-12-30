using Avalonia.Controls;

namespace JaSeq.Views;

/// <summary>
/// 右侧运行日志面板：显示公共日志并可清空、收起、暂停记录。
/// </summary>
public partial class LogPanelView : UserControl
{
    /// <summary>
    /// 初始化面板并加载 XAML 资源。
    /// </summary>
    public LogPanelView()
    {
        InitializeComponent();
    }
}
