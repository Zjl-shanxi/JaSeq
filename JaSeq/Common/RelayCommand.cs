using System;
using System.Windows.Input;

namespace JaSeq.Common;

/// <summary>
/// 轻量命令实现，供导航菜单等非视图模型对象绑定按钮使用。
/// <para>项目未引入 MVVM 工具包，视图模型内的方法由框架直接按方法名绑定命令；
/// 这里只为普通类（如 <see cref="MenusItem"/>）补一份最小实现，避免为少量命令新增第三方依赖。</para>
/// </summary>
public class RelayCommand : ICommand
{
    private readonly Action<object?> _execute;

    private readonly Func<object?, bool>? _canExecute;

    /// <summary>
    /// 初始化带参数命令。
    /// </summary>
    /// <param name="execute">命令执行体，不能为 null。</param>
    /// <param name="canExecute">可执行性判断，返回 false 时绑定按钮自动置灰；为 null 表示始终可执行。</param>
    /// <exception cref="ArgumentNullException"><paramref name="execute"/> 为 null 时抛出。</exception>
    public RelayCommand(Action<object?> execute, Func<object?, bool>? canExecute = null)
    {
        _execute = execute ?? throw new ArgumentNullException(nameof(execute));
        _canExecute = canExecute;
    }

    /// <summary>
    /// 初始化无参命令。
    /// </summary>
    /// <param name="execute">命令执行体。</param>
    /// <param name="canExecute">可执行性判断。</param>
    public RelayCommand(Action execute, Func<bool>? canExecute = null)
        : this(_ => execute(), canExecute is null ? null : _ => canExecute())
    {
    }

    /// <summary>
    /// 命令可执行性变化事件，由 <see cref="RaiseCanExecuteChanged"/> 主动触发。
    /// </summary>
    public event EventHandler? CanExecuteChanged;

    /// <summary>
    /// 判断当前命令是否可以执行。
    /// </summary>
    /// <param name="parameter">命令参数。</param>
    /// <returns>可以执行返回 true。</returns>
    public bool CanExecute(object? parameter) => _canExecute?.Invoke(parameter) ?? true;

    /// <summary>
    /// 执行命令。
    /// </summary>
    /// <param name="parameter">命令参数。</param>
    public void Execute(object? parameter) => _execute(parameter);

    /// <summary>
    /// 通知界面重新查询 <see cref="CanExecute"/>。
    /// </summary>
    public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}
