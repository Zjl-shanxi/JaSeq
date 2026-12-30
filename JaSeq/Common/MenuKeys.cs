namespace JaSeq.Common;

/// <summary>
/// 页面导航键常量。
/// <para>取值取自页面视图类型名，只作为菜单项与导航定位的内部键，真正的视图创建由
/// <see cref="ViewModels.MainViewModel"/> 的页面创建方法完成。使用 <c>nameof</c> 而非字面量，
/// 视图改名时取值自动跟随，不会留下失配的字符串。</para>
/// </summary>
public static class MenuKeys
{
    /// <summary>SSH 代理（本地端口转发）。</summary>
    public const string SSH代理 = nameof(Views.SshForwardView);
}
