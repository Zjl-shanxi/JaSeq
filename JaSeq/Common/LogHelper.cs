using System;
using System.IO;

namespace JaSeq.Common
{
    public class LogHelper
    {
        /// <summary>
        /// 一般信息标识字段
        /// </summary>
        private static readonly bool InfoOn = true;

        /// <summary>
        /// 错误信息标识字段
        /// </summary>
        private static readonly bool ErrorOn = true;

        /// <summary>
        /// 写日志执行标识字段
        /// </summary>
        private static readonly bool EnableOn = true;

        /// <summary>
        /// 写日志执行标识字段
        /// </summary>
        private static readonly bool EnableOnReturn = true;

        /// <summary>
        /// 执行对象所
        /// </summary>
        private static readonly object SyncLocker = new object();

        /// <summary>
        /// 执行对象所
        /// </summary>
        private static readonly object SyncLockerReturn = new object();

        /// <summary>
        /// 接口返回数据记录日志
        /// </summary>
        private static readonly bool InfoReturnOn = true;

        /// <summary>
        /// 记录一般信息
        /// </summary>
        /// <param name="message">信息内容</param>
        public static void Info(string message)
        {
            if (InfoOn)
            {
                Log("INFO", message);
            }
        }

        /// <summary>
        /// 记录一般信息
        /// </summary>
        /// <param name="message">信息内容</param>
        public static void InfoReturn(string message)
        {
            if (InfoReturnOn)
            {
                LogReturn("INFO", message);
            }
        }

        /// <summary>
        /// 记录错误信息
        /// </summary>
        /// <param name="message">信息内容</param>
        public static void Error(string message)
        {
            if (ErrorOn)
            {
                Log("ERROR", message);
            }
        }

        /// <summary>
        /// 记录异常信息
        /// </summary>
        /// <param name="message">信息内容</param>
        /// <param name="ex">异常内容</param>
        public static void Error(string message, Exception ex)
        {
            if (ErrorOn)
            {
                Error(message);
                Error("异常信息:" + ex.Message);
                Error("Source:" + ex.Source);
                Error("StackTrace:" + ex.StackTrace);
            }
        }

        /// <summary>
        /// 日志信息
        /// </summary>
        /// <param name="type"></param>
        /// <param name="message"></param>
        private static void Log(string type, string message)
        {
            if (EnableOn)
            {
                lock (SyncLocker)
                {
                    string folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logReset");
                    folder = Path.Combine(folder, type);
                    if (!Directory.Exists(folder))
                    {
                        Directory.CreateDirectory(folder);
                    }

                    int fileNumber = 1;
                    string file = Path.Combine(folder, $"log-{DateTime.Now:yyyyMMdd}_{fileNumber:D3}.txt");

                    if (File.Exists(file) && new FileInfo(file).Length > 50 * 1024 * 1024)
                    {
                        // Create a new log file with a numbered suffix
                        do
                        {
                            fileNumber++;
                            file = Path.Combine(folder, $"log-{DateTime.Now:yyyyMMdd}_{fileNumber:D3}.txt");
                        }
                        while (File.Exists(file) && new FileInfo(file).Length > 50 * 1024 * 1024);
                    }

                    string currentDateString = DateTime.Now.ToString("yyyyMMdd");
                    if (!File.Exists(file) && !file.Contains(currentDateString))
                    {
                        // Create a new log file for the current day
                        file = Path.Combine(folder, $"log-{DateTime.Now:yyyyMMdd}_{fileNumber:D3}.txt");
                    }

                    message = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + " [" + type + "]: " + message;
                    try
                    {
                        File.AppendAllLines(file,
                            new string[1]
                            {
                                message
                            });
                    }
                    catch (IOException)
                    {
                    }
                }
            }
        }

        /// <summary>
        /// 日志信息
        /// </summary>
        /// <param name="type"></param>
        /// <param name="message"></param>
        private static void LogReturn(string type, string message)
        {
            if (EnableOnReturn)
            {
                lock (SyncLockerReturn)
                {
                    string folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logReset");
                    folder = Path.Combine(folder, "IReturn");
                    if (!Directory.Exists(folder))
                    {
                        Directory.CreateDirectory(folder);
                    }

                    int fileNumber = 1;
                    string file = Path.Combine(folder, $"logReturn-{DateTime.Now:yyyyMMdd}_{fileNumber:D3}.txt");

                    if (File.Exists(file) && new FileInfo(file).Length >= 50 * 1024 * 1024)
                    {
                        // Create a new log file with a numbered suffix
                        do
                        {
                            fileNumber++;
                            file = Path.Combine(folder, $"logReturn-{DateTime.Now:yyyyMMdd}_{fileNumber:D3}.txt");
                        }
                        while (File.Exists(file) && new FileInfo(file).Length > 50 * 1024 * 1024);
                    }

                    string currentDateString = DateTime.Now.ToString("yyyyMMdd");
                    if (!File.Exists(file) && !file.Contains(currentDateString))
                    {
                        // Create a new log file for the current day
                        file = Path.Combine(folder, $"logReturn-{DateTime.Now:yyyyMMdd}_{fileNumber:D3}.txt");
                    }

                    message = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + " [" + type + "]: " + message;
                    try
                    {
                        File.AppendAllLines(file,
                            new string[1]
                            {
                                message
                            });
                    }
                    catch (IOException)
                    {
                    }
                }
            }
        }

    }
}
