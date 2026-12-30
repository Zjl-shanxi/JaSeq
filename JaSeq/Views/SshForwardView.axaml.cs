using Avalonia.Controls;
using Avalonia.Input;

using JaSeq.ViewModels;

namespace JaSeq.Views;

/// <summary>
/// SSH 代理（本地端口转发）页面。
/// </summary>
public partial class SshForwardView : UserControl
{
    /// <summary>
    /// 初始化页面并加载 XAML 资源。
    /// </summary>
    public SshForwardView()
    {
        InitializeComponent();
    }

    /// <summary>
    /// 点击 MFA 动态码文本时直接复制到系统剪贴板。
    /// </summary>
    /// <param name="sender">事件源（MFA 动态码文本块）。</param>
    /// <param name="e">指针事件参数。</param>
    private void OnMfaCodePointerPressed(object? sender, PointerPressedEventArgs e)
    {
        // 只响应鼠标左键或触摸，避免右键等其它按键也触发复制。
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            return;
        }

        if (DataContext is SshForwardViewModel viewModel)
        {
            viewModel.CopyMfaCode();
        }
    }

    /// <summary>
    /// 转发列表单元格编辑结束时立即保存，避免行内修改后还需要手动点保存。
    /// </summary>
    /// <param name="sender">事件源（端口转发 DataGrid）。</param>
    /// <param name="e">单元格编辑结束事件参数。</param>
    private void OnPortGridCellEditEnded(object? sender, DataGridCellEditEndedEventArgs e)
    {
        if (DataContext is SshForwardViewModel viewModel)
        {
            viewModel.SavePortForwardsAutomatically();
        }
    }
}
