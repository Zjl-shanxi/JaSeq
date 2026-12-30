using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

using Avalonia.Threading;

namespace JaSeq.Common;

/// <summary>
/// 支持跨线程写入的 <see cref="ObservableCollection{T}"/>。
/// <para>问题背景：<see cref="ObservableCollection{T}"/> 自身不校验线程，但 Avalonia 的
/// <c>ItemsControl</c> 订阅了集合变更通知，会据此增删可视化容器并做 UI 线程校验。
/// 若后台线程（心跳重连、SSH 回调、端口探测）直接 <c>Add</c> / <c>Clear</c>，
/// 轻则界面不刷新，重则抛 <c>InvalidOperationException</c>（Call from invalid thread）。</para>
/// <para>本类型把所有结构性修改重定向到 UI 线程执行，因此调用方可以在任意线程写日志。
/// 代价是单次修改会同步等待 UI 线程完成一次操作，不要在「UI 线程正阻塞等待该后台任务」的
/// 场景下使用（本项目已消除 <c>.Wait()</c> / <c>.Result</c> 式阻塞等待，不构成死锁）。</para>
/// </summary>
/// <typeparam name="T">集合元素类型。</typeparam>
public class ThreadSafeObservableCollection<T> : ObservableCollection<T>
{
    /// <summary>
    /// 初始化一个空集合。
    /// </summary>
    public ThreadSafeObservableCollection()
    {
    }

    /// <summary>
    /// 用已有元素初始化集合。
    /// <para>直接走基类的批量构造，不逐项触发 <see cref="ObservableCollection{T}.InsertItem"/>，
    /// 因此可以在非 UI 线程构造而不会提前切线程。</para>
    /// </summary>
    /// <param name="collection">用于填充集合的初始元素。</param>
    public ThreadSafeObservableCollection(IEnumerable<T> collection)
        : base(collection)
    {
    }

    /// <summary>
    /// 在指定位置插入元素，非 UI 线程调用时自动切回 UI 线程。
    /// </summary>
    /// <param name="index">插入位置；越界时钳制到合法范围。</param>
    /// <param name="item">待插入元素。</param>
    protected override void InsertItem(int index, T item)
    {
        if (TryRunOnUIThread(() => InsertItemCore(index, item)))
        {
            return;
        }

        InsertItemCore(index, item);
    }

    /// <summary>
    /// 替换指定位置的元素，非 UI 线程调用时自动切回 UI 线程。
    /// </summary>
    /// <param name="index">元素位置；越界时忽略本次操作。</param>
    /// <param name="item">新元素。</param>
    protected override void SetItem(int index, T item)
    {
        if (TryRunOnUIThread(() => SetItemCore(index, item)))
        {
            return;
        }

        SetItemCore(index, item);
    }

    /// <summary>
    /// 移除指定位置的元素，非 UI 线程调用时自动切回 UI 线程。
    /// </summary>
    /// <param name="index">元素位置；越界时忽略本次操作。</param>
    protected override void RemoveItem(int index)
    {
        if (TryRunOnUIThread(() => RemoveItemCore(index)))
        {
            return;
        }

        RemoveItemCore(index);
    }

    /// <summary>
    /// 移动元素位置，非 UI 线程调用时自动切回 UI 线程。
    /// </summary>
    /// <param name="oldIndex">原位置；越界时忽略本次操作。</param>
    /// <param name="newIndex">目标位置；越界时忽略本次操作。</param>
    protected override void MoveItem(int oldIndex, int newIndex)
    {
        if (TryRunOnUIThread(() => MoveItemCore(oldIndex, newIndex)))
        {
            return;
        }

        MoveItemCore(oldIndex, newIndex);
    }

    /// <summary>
    /// 清空集合，非 UI 线程调用时自动切回 UI 线程。
    /// </summary>
    protected override void ClearItems()
    {
        if (TryRunOnUIThread(ClearItemsCore))
        {
            return;
        }

        ClearItemsCore();
    }

    /// <summary>
    /// 判断当前线程是否需要切回 UI 线程；需要时直接在那里执行修改。
    /// </summary>
    /// <param name="action">需要串行化的集合修改操作。</param>
    /// <returns>已由 UI 线程接管时返回 <see langword="true"/>，调用方不应再重复执行。</returns>
    private static bool TryRunOnUIThread(Action action)
    {
        Dispatcher? dispatcher = Dispatcher.UIThread;
        if (dispatcher == null || dispatcher.CheckAccess())
        {
            return false;
        }

        dispatcher.Invoke(action);
        return true;
    }

    /// <summary>
    /// 真正执行插入；切换到 UI 线程后集合可能已被其它操作改动，故重新钳制索引。
    /// </summary>
    /// <param name="index">插入位置。</param>
    /// <param name="item">待插入元素。</param>
    private void InsertItemCore(int index, T item)
    {
        base.InsertItem(Math.Clamp(index, 0, Count), item);
    }

    /// <summary>
    /// 真正执行替换；目标元素可能已被移除，越界时放弃本次替换。
    /// </summary>
    /// <param name="index">元素位置。</param>
    /// <param name="item">新元素。</param>
    private void SetItemCore(int index, T item)
    {
        if (index < 0 || index >= Count)
        {
            return;
        }

        base.SetItem(index, item);
    }

    /// <summary>
    /// 真正执行移除；目标元素可能已被移除，越界时放弃本次移除。
    /// </summary>
    /// <param name="index">元素位置。</param>
    private void RemoveItemCore(int index)
    {
        if (index < 0 || index >= Count)
        {
            return;
        }

        base.RemoveItem(index);
    }

    /// <summary>
    /// 真正执行移动；源或目标位置失效时放弃本次移动。
    /// </summary>
    /// <param name="oldIndex">原位置。</param>
    /// <param name="newIndex">目标位置。</param>
    private void MoveItemCore(int oldIndex, int newIndex)
    {
        if (oldIndex < 0 || oldIndex >= Count || newIndex < 0 || newIndex >= Count)
        {
            return;
        }

        base.MoveItem(oldIndex, newIndex);
    }

    /// <summary>
    /// 真正执行清空。
    /// </summary>
    private void ClearItemsCore()
    {
        base.ClearItems();
    }
}
