using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;

using Avalonia.Media;

namespace JaSeq.Common;

/// <summary>
/// 主界面侧栏导航菜单项。
/// <para>分组标题通过 <see cref="IsSeparator"/> 区分；普通项点击后触发 <see cref="NavigateCommand"/>，
/// 由主视图模型切换到对应功能页面。新增功能时只需在主视图模型的菜单构建处补一项。</para>
/// </summary>
public class MenusItem : INotifyPropertyChanged
{
    private bool _isSelected;

    /// <summary>
    /// 初始化菜单项，同时创建导航命令。
    /// </summary>
    public MenusItem()
    {
        NavigateCommand = new RelayCommand(_ => OnNavigate?.Invoke(Key));
    }

    /// <summary>
    /// 菜单唯一键，取值见 <see cref="MenuKeys"/>。
    /// </summary>
    public string? Key { get; set; }

    /// <summary>
    /// 菜单显示文本。
    /// </summary>
    public string? Header { get; set; }

    /// <summary>
    /// 菜单图标的矢量路径数据。
    /// </summary>
    public Geometry? GeometryData { get; set; }

    /// <summary>
    /// 是否为分组标题（不参与导航）。
    /// </summary>
    public bool IsSeparator { get; set; }

    /// <summary>
    /// 当前菜单是否处于选中状态，供侧栏高亮使用。
    /// </summary>
    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (_isSelected == value)
            {
                return;
            }

            _isSelected = value;
            RaisePropertyChanged();
        }
    }

    /// <summary>
    /// 导航命令，绑定到侧栏导航按钮。
    /// </summary>
    public ICommand NavigateCommand { get; }

    /// <summary>
    /// 导航回调，参数为菜单键。
    /// </summary>
    public Action<string?>? OnNavigate { get; set; }

    /// <summary>
    /// 子菜单项，保留以支持后续二级菜单。
    /// </summary>
    public ObservableCollection<MenusItem> Children { get; } = new();

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>
    /// 触发属性变更通知。
    /// </summary>
    /// <param name="propertyName">变更的属性名，默认取调用方成员名。</param>
    protected void RaisePropertyChanged([CallerMemberName] string? propertyName = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
