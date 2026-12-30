using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using System;

namespace JaSeq.Views;

/// <summary>
/// 应用主窗口：承载自绘品牌标题栏 + 业务主视图。
/// 由于 Windows 10 不支持 DWM 标题栏染色，此处关闭系统装饰，
/// 由 <c>AppTitleBar</c> 自行绘制并接管窗口拖拽 / 最大化交互。
/// </summary>
public partial class MainWindow : Window
{
    /// <summary>
    /// 初始化窗口并订阅窗口状态变化，用于同步最大化 / 还原图标。
    /// </summary>
    public MainWindow()
    {
        InitializeComponent();
        SyncMaximizeVisual();
        PropertyChanged += OnWindowPropertyChanged;
    }

    /// <summary>
    /// 窗口首次显示后刷新标题栏图标，避免初始化阶段拿不到最终窗口状态。
    /// </summary>
    /// <param name="e">打开事件参数。</param>
    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);
        SyncMaximizeVisual();
    }

    /// <summary>
    /// 窗口属性变化回调：仅在窗口状态或可缩放能力变化时刷新标题栏图标。
    /// </summary>
    /// <param name="sender">事件源。</param>
    /// <param name="e">属性变更参数。</param>
    private void OnWindowPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == WindowStateProperty || e.Property == CanResizeProperty)
        {
            SyncMaximizeVisual();
        }
    }

    /// <summary>
    /// 按当前窗口状态切换标题栏右上角的最大化 / 还原图标，并隐藏不可用按钮。
    /// </summary>
    private void SyncMaximizeVisual()
    {
        bool canResize = CanResize;
        bool isMaximized = WindowState == WindowState.Maximized;

        // 不可缩放的窗口不提供最大化入口，否则点击后无视觉效果反而让用户困惑
        TitleBarMaximizeButton.IsVisible = canResize;
        TitleBarMaximizeIcon.IsVisible = !isMaximized;
        TitleBarRestoreIcon.IsVisible = isMaximized;
        ToolTip.SetTip(TitleBarMaximizeButton, isMaximized ? "向下还原" : "最大化");
        AutomationProperties.SetName(TitleBarMaximizeButton, isMaximized ? "向下还原" : "最大化");
    }

    /// <summary>
    /// 标题栏按下左键并拖动时移动窗口。
    /// </summary>
    /// <param name="sender">事件源。</param>
    /// <param name="e">指针事件参数。</param>
    private void OnTitleBarPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            return;
        }

        // 窗口按钮自行处理点击，不触发窗口拖拽
        if (e.Source is Control source && FindAncestor<Button>(source) != null)
        {
            return;
        }

        try
        {
            BeginMoveDrag(e);
        }
        catch (InvalidOperationException)
        {
            // 极少数平台下窗口尚未创建完成时无法拖拽，忽略即可
        }
    }

    /// <summary>
    /// 双击标题栏在最大化与还原之间切换（仅可缩放窗口响应）。
    /// </summary>
    /// <param name="sender">事件源。</param>
    /// <param name="e">点击事件参数。</param>
    private void OnTitleBarDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (e.Source is Control source && FindAncestor<Button>(source) != null)
        {
            return;
        }

        ToggleMaximize();
    }

    /// <summary>
    /// 最小化按钮：把窗口收起到任务栏。
    /// </summary>
    /// <param name="sender">事件源。</param>
    /// <param name="e">点击事件参数。</param>
    private void OnTitleBarMinimizeClick(object? sender, RoutedEventArgs e)
    {
        WindowState = WindowState.Minimized;
    }

    /// <summary>
    /// 最大化 / 还原按钮。
    /// </summary>
    /// <param name="sender">事件源。</param>
    /// <param name="e">点击事件参数。</param>
    private void OnTitleBarMaximizeClick(object? sender, RoutedEventArgs e)
    {
        ToggleMaximize();
    }

    /// <summary>
    /// 关闭按钮：退出应用。
    /// </summary>
    /// <param name="sender">事件源。</param>
    /// <param name="e">点击事件参数。</param>
    private void OnTitleBarCloseClick(object? sender, RoutedEventArgs e)
    {
        Close();
    }

    /// <summary>
    /// 在最大化与普通之间切换；不可缩放的窗口保持原状。
    /// </summary>
    private void ToggleMaximize()
    {
        if (!CanResize)
        {
            return;
        }

        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    }

    /// <summary>
    /// 在可视树中向上查找指定类型的祖先控件，用于判断事件是否落在按钮内部。
    /// </summary>
    /// <typeparam name="T">目标控件类型。</typeparam>
    /// <param name="control">起始控件。</param>
    /// <returns>找到的祖先控件；未找到返回 <c>null</c>。</returns>
    private static T? FindAncestor<T>(Control control) where T : Control
    {
        for (Control? current = control; current != null; current = current.Parent as Control)
        {
            if (current is T match)
            {
                return match;
            }
        }

        return null;
    }
}
