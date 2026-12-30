using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using SensorTallyStandard;
using JaSeq.Common;
using JaSeq.DataHelper;
using JaSeq.ViewModels;
using JaSeq.Views;
using System;
using Serilog.Events;

namespace JaSeq;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        SerilogHelper.Initialize(logFilePath: "logs/log-.txt");
        SerilogHelper.Initialize(
            logFilePath: "logs/JaSeq-.log",
            outputTemplate: "{Timestamp:HH:mm:ss.fff} [{Level}] {Message}{NewLine}{Exception}",
            minimumLevel: LogEventLevel.Information,
            5);
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            InitParam();
            desktop.MainWindow = new MainWindow { DataContext = MainViewModel.Instance };
            var topLevel = TopLevel.GetTopLevel(desktop.MainWindow);
            GlobalSingletonHelper.TopLevel = topLevel;
            GlobalSingletonHelper.StorageProvider = topLevel.StorageProvider;
        }
        else if (ApplicationLifetime is ISingleViewApplicationLifetime singleViewPlatform)
        {
            InitParam();
            singleViewPlatform.MainView = new MainView { DataContext = MainViewModel.Instance };
            var topLevel = TopLevel.GetTopLevel(singleViewPlatform.MainView);
            GlobalSingletonHelper.TopLevel = topLevel;
            GlobalSingletonHelper.StorageProvider = topLevel.StorageProvider;
        }

        base.OnFrameworkInitializationCompleted();
        AppDomain.CurrentDomain.UnhandledException += HandleGlobalException;
        AppDomain.CurrentDomain.ProcessExit += CurrentDomain_ProcessExit;
    }

    private void CurrentDomain_ProcessExit(object? sender, EventArgs e)
    {
        try
        {
            // 退出前释放 SSH 连接与本地监听端口，避免下次启动时被残留占用。
            MainViewModel.Instance.DataClient.DisposeSsh();
        }
        catch (Exception ex)
        {
            LogHelper.Error("释放 SSH 连接资源失败", ex);
        }

        SensorTimeStatisticsHelper.StopAutoStatistics();
        LogHelper.Info(" -----------------------程序退出 -----------------------");
    }

    private void HandleGlobalException(object sender, UnhandledExceptionEventArgs e)
    {
        try
        {
            // 记录全局异常的处理逻辑
            Exception exception = (Exception)e.ExceptionObject;
            LogHelper.Error("HandleGlobalException 全局异常", exception);
        }
        catch (Exception ex)
        {
            LogHelper.Error("HandleGlobalException 全局异常[catch]", ex);
        }
    }

    private void InitParam()
    {
        MainViewModel.Instance.Init();

        // 已取消登录页，启动后直接进入主页面；底栏账号信息取注册表中最近一次登录记录。
        var login = RegistryConfigManager.GetLatestLogin();
        if (login != null)
        {
            MainViewModel.Instance.Model.SystemState.UserPhone = login.Phone;
            MainViewModel.Instance.Model.SystemState.UserName = login.DeskName;
        }
    }
}
