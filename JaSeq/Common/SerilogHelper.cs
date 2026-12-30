using Serilog;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Serilog.Events;

namespace JaSeq.Common
{
    public static class SerilogHelper
    {
        private static ILogger _logger;
        private static readonly object _lock = new object();

        /// <summary>
        /// 初始化Serilog日志配置
        /// </summary>
        /// <param name="logFilePath">日志文件路径，默认为"logs/log-.txt"</param>
        /// <param name="outputTemplate">日志输出模板</param>
        /// <param name="minimumLevel">最低日志级别，默认为Debug</param>
        /// <param name="retainedFileDays">保留日志文件的天数，默认30天</param>
        public static void Initialize(string logFilePath = "logs/log-.txt",
            string outputTemplate = "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} [{Level:u3}] {Message:lj}{NewLine}{Exception}",
            LogEventLevel minimumLevel = LogEventLevel.Debug,
            int retainedFileDays = 30)
        {
            lock (_lock)
            {
                if (_logger != null)
                {
                    return;
                }

                _logger = new LoggerConfiguration()
                    // 修正：使用传入的 minimumLevel 而非固定 Debug
                    .MinimumLevel.Is(minimumLevel)
                    // 保留原有文件输出逻辑
                    .WriteTo.File(
                        path: logFilePath,
                        rollingInterval: RollingInterval.Day,
                        rollOnFileSizeLimit: true, // 按文件大小滚动（可选）
                        fileSizeLimitBytes: 104857600, // 10MB
                        retainedFileCountLimit: 100,
                        restrictedToMinimumLevel: minimumLevel,
                        outputTemplate: outputTemplate,
                        retainedFileTimeLimit: TimeSpan.FromDays(retainedFileDays))
                    .CreateLogger();

                Log.Logger = _logger;
            }
        }

        /// <summary>
        /// 记录调试信息
        /// </summary>
        /// <param name="message">日志消息</param>
        /// <param name="args">参数</param>
        public static void Debug(string message, params object[] args)
        {
            EnsureInitialized();
            _logger.Debug(message, args);
        }

        /// <summary>
        /// 记录一般信息
        /// </summary>
        /// <param name="message">日志消息</param>
        /// <param name="args">参数</param>
        public static void Information(string message, params object[] args)
        {
            EnsureInitialized();
            _logger.Information(message, args);
        }

        /// <summary>
        /// 记录警告信息
        /// </summary>
        /// <param name="message">日志消息</param>
        /// <param name="args">参数</param>
        public static void Warning(string message, params object[] args)
        {
            EnsureInitialized();
            _logger.Warning(message, args);
        }

        /// <summary>
        /// 记录错误信息
        /// </summary>
        /// <param name="message">日志消息</param>
        /// <param name="args">参数</param>
        public static void Error(string message, params object[] args)
        {
            EnsureInitialized();
            _logger.Error(message, args);
        }

        /// <summary>
        /// 记录错误信息（带异常）
        /// </summary>
        /// <param name="exception">异常对象</param>
        /// <param name="message">日志消息</param>
        /// <param name="args">参数</param>
        public static void Error(Exception exception, string message, params object[] args)
        {
            EnsureInitialized();
            _logger.Error(exception, message, args);
        }

        /// <summary>
        /// 记录严重错误信息
        /// </summary>
        /// <param name="message">日志消息</param>
        /// <param name="args">参数</param>
        public static void Fatal(string message, params object[] args)
        {
            EnsureInitialized();
            _logger.Fatal(message, args);
        }

        /// <summary>
        /// 记录严重错误信息（带异常）
        /// </summary>
        /// <param name="exception">异常对象</param>
        /// <param name="message">日志消息</param>
        /// <param name="args">参数</param>
        public static void Fatal(Exception exception, string message, params object[] args)
        {
            EnsureInitialized();
            _logger.Fatal(exception, message, args);
        }

        /// <summary>
        /// 确保日志系统已初始化
        /// </summary>
        private static void EnsureInitialized()
        {
            if (_logger == null)
            {
                // 如果没有初始化，使用默认配置初始化
                Initialize();
            }
        }

        /// <summary>
        /// 关闭并刷新日志
        /// </summary>
        public static void CloseAndFlush()
        {
            Log.CloseAndFlush();
        }
    }
}
