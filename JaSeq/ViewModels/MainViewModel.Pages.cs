using System.Collections.ObjectModel;
using System.Linq;

using Avalonia.Controls;
using Avalonia.Media;

using JaSeq.Common;
using JaSeq.Views;

namespace JaSeq.ViewModels;

/// <summary>
/// 主视图模型的导航与页面承载部分。
/// <para>导航采用自绘侧栏：<see cref="MenusItems"/> 提供分组菜单，选中项驱动
/// <see cref="Content"/> 切换到对应页面视图。页面视图在 <see cref="CreatePageView"/> 里集中创建，
/// 不依赖全局数据模板或反射查找；新增页面只需在菜单构建与该方法里各补一行，漏写会直接编译报错。</para>
/// </summary>
public partial class MainViewModel
{
    private ObservableCollection<MenusItem>? _menusItems;

    /// <summary>
    /// 侧栏导航菜单集合，首次访问时构建（构建过程会选中第一项并创建首屏页面）。
    /// </summary>
    public ObservableCollection<MenusItem> MenusItems
    {
        get
        {
            if (_menusItems == null)
            {
                InitMenusItems();
            }

            return _menusItems!;
        }
    }

    private MenusItem? _selectedMenusItem;

    /// <summary>
    /// 当前选中的菜单项，变更时切换主内容区页面并同步顶栏标题。
    /// </summary>
    public MenusItem? SelectedMenusItem
    {
        get => _selectedMenusItem;
        set
        {
            if (ReferenceEquals(_selectedMenusItem, value))
            {
                return;
            }

            SetProperty(ref _selectedMenusItem, value);

            if (_menusItems != null)
            {
                foreach (MenusItem item in _menusItems)
                {
                    item.IsSelected = ReferenceEquals(item, value);
                }
            }

            CurrentPageTitle = value?.Header ?? string.Empty;
            Content = CreatePageView(value?.Key);
        }
    }

    private Control? _content;

    /// <summary>
    /// 主内容区当前页面视图（控件实例），主视图的内容控件直接呈现它。
    /// </summary>
    public Control? Content
    {
        get => _content;
        set => SetProperty(ref _content, value);
    }

    private string _currentPageTitle = string.Empty;

    /// <summary>
    /// 当前页面标题，显示在底栏当前模块提示中。
    /// </summary>
    public string CurrentPageTitle
    {
        get => _currentPageTitle;
        set => SetProperty(ref _currentPageTitle, value);
    }

    /// <summary>
    /// 构建侧栏导航菜单，并默认停留在 SSH 代理页。
    /// </summary>
    private void InitMenusItems()
    {
        var items = new ObservableCollection<MenusItem>();

        items.Add(CreateGroup("连接管理"));
        items.Add(CreateItem(MenuKeys.SSH代理, "SSH 代理", "M6,4 H18 V8 H6 Z M4,9 H20 V20 H4 Z M8,12 V17 H16 V12 Z"));

        _menusItems = items;
        SelectedMenusItem = items.First(i => !i.IsSeparator);
    }

    /// <summary>
    /// 创建分组标题菜单项。
    /// </summary>
    /// <param name="header">分组标题文本。</param>
    /// <returns>分组标题项。</returns>
    private static MenusItem CreateGroup(string header)
    {
        return new MenusItem { Header = header, IsSeparator = true };
    }

    /// <summary>
    /// 创建可导航菜单项。
    /// </summary>
    /// <param name="key">菜单键，取值见 <see cref="MenuKeys"/>。</param>
    /// <param name="header">显示文本。</param>
    /// <param name="geometry">图标路径数据。</param>
    /// <returns>可导航菜单项。</returns>
    private MenusItem CreateItem(string key, string header, string geometry)
    {
        return new MenusItem
        {
            Key = key,
            Header = header,
            GeometryData = Geometry.Parse(geometry),
            OnNavigate = NavigateTo
        };
    }

    /// <summary>
    /// 按菜单键切换页面。
    /// </summary>
    /// <param name="key">菜单键，为空时忽略。</param>
    public void NavigateTo(string? key)
    {
        if (string.IsNullOrEmpty(key))
        {
            return;
        }

        MenusItem? target = MenusItems.FirstOrDefault(i => !i.IsSeparator && i.Key == key);
        if (target != null)
        {
            SelectedMenusItem = target;
        }
    }

    /// <summary>
    /// 按菜单键创建页面视图，并把对应页面的视图模型设为它的数据上下文。
    /// <para>视图模型由主视图模型长期持有（业务数据与后台周期任务都挂在上面），
    /// 视图每次进入页面重新创建，让滚动位置、展开面板等控件级状态回到初始值，业务数据不丢。</para>
    /// </summary>
    /// <param name="key">菜单键，取值见 <see cref="MenuKeys"/>。</param>
    /// <returns>可直接放进内容区的页面视图；键无效时返回 SSH 代理页。</returns>
    private Control CreatePageView(string? key)
    {
        return key switch
        {
            MenuKeys.SSH代理 => new SshForwardView { DataContext = SshForwardVM },
            _ => new SshForwardView { DataContext = SshForwardVM },
        };
    }
}
