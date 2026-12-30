using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;

namespace JaSeq.Common
{
    public static class ExceptionHandler
    {
        /// <summary>
        /// 处理异常并返回人性化提示语
        /// </summary>
        /// <param name="ex">原始异常</param>
        /// <param name="customTip">自定义兜底提示（可选）</param>
        /// <returns>分类+用户提示语+原始异常</returns>
        public static (ExceptionCategory Category, string UserTip, Exception RealEx) HandleException(Exception ex, string customTip = null)
        {
            // 解包AggregateException（Task包装的异常）
            var realEx = UnwrapAggregateException(ex);

            // 1. 空对象/空引用异常
            if (realEx is NullReferenceException ||
                realEx.Message.Contains("对象引用未设置为对象的实例") ||
                realEx.Message.Contains("NullReference") ||
                realEx.Message.Contains("Object reference not set to an instance of an object") ||
                realEx.Message.Contains("is null"))
            {
                return (
                    ExceptionCategory.NullReference,
                    "数据加载失败：关键对象为空，请刷新页面或重启应用后重试",
                    realEx
                );
            }

            // 2. 资源加载失败（文件/图片/配置/程序集）
            if (realEx is FileNotFoundException ||
                realEx is DirectoryNotFoundException ||
                realEx is System.Reflection.ReflectionTypeLoadException ||
                realEx.Message.Contains("资源加载失败") ||
                realEx.Message.Contains("找不到文件") ||
                realEx.Message.Contains("Resource") ||
                realEx.Message.Contains("load failed"))
            {
                return (
                    ExceptionCategory.ResourceLoadFailed,
                    "资源加载失败：缺少必要的配置/文件，请检查应用完整性",
                    realEx
                );
            }

            // 3. 文件占用/读写异常
            if (realEx is IOException ioEx && ioEx.HResult == -2147024864 || // 文件占用HResult
                realEx.Message.Contains("being used by another process") ||
                realEx.Message.Contains("文件被占用") ||
                realEx.Message.Contains("拒绝访问") ||
                realEx is UnauthorizedAccessException)
            {
                return (
                    ExceptionCategory.FileAccessFailed,
                    "文件操作失败：该文件正在被其他程序占用，请关闭相关程序后重试",
                    realEx
                );
            }

            // 4. 网络异常（502/503/504/SSL/连接超时等）
            if (IsNetworkException(realEx))
            {
                var networkTip = GetNetworkExceptionTip(realEx);
                return (ExceptionCategory.NetworkError, networkTip, realEx);
            }

            // 5. 数据解析异常（JSON/XML/格式错误）
            if (realEx is System.Text.Json.JsonException ||
                realEx is System.Xml.XmlException ||
                realEx.Message.Contains("解析失败") ||
                realEx.Message.Contains("格式错误") ||
                realEx.Message.Contains("Parse error"))
            {
                return (
                    ExceptionCategory.DataParseError,
                    "数据解析失败：服务器返回数据格式异常，请稍后重试",
                    realEx
                );
            }

            // 6. 权限不足
            if (realEx.Message.Contains("权限不足") ||
                realEx.Message.Contains("Permission denied") ||
                realEx is System.Security.SecurityException)
            {
                return (
                    ExceptionCategory.PermissionDenied,
                    "操作失败：当前账号权限不足，请联系管理员提升权限",
                    realEx
                );
            }

            // 7. 未知异常（兜底）
            var defaultTip = customTip ?? $"操作失败：{realEx.Message}".TrimEnd('.') + "，请联系技术人员排查";
            return (ExceptionCategory.Unknown, defaultTip, realEx);
        }

        /// <summary>
        /// 解包AggregateException，获取真实异常
        /// </summary>
        private static Exception UnwrapAggregateException(Exception ex)
        {
            if (ex is AggregateException aggEx)
            {
                var flattened = aggEx.Flatten();
                return flattened.InnerException ?? flattened.InnerExceptions.FirstOrDefault() ?? ex;
            }
            return ex;
        }

        /// <summary>
        /// 判断是否为网络异常
        /// </summary>
        private static bool IsNetworkException(Exception ex)
        {
            return ex is HttpRequestException ||
                   ex is WebException ||
                   ex.Message.Contains("502") ||
                   ex.Message.Contains("503") ||
                   ex.Message.Contains("504") ||
                   ex.Message.Contains("SSL connection") ||
                   ex.Message.Contains("Call failed") ||
                   ex.Message.Contains("网关") ||
                   ex.Message.Contains("网络") ||
                   ex.Message.Contains("请求超时") ||
                   ex.Message.Contains("连接失败");
        }

        /// <summary>
        /// 获取网络异常的人性化提示
        /// </summary>
        private static string GetNetworkExceptionTip(Exception ex)
        {
            var msg = ex.Message.ToLower();
            return msg.Contains("502") || msg.Contains("网关异常")
                ? "网络请求失败：网关异常，请检查网络连接或稍后重试"
                : msg.Contains("503") || msg.Contains("service temporarily unavailable")
                    ? "网络请求失败：服务器暂时不可用，请稍后重试"
                    : msg.Contains("504") || msg.Contains("gateway time-out")
                        ? "网络请求失败：网关超时，请检查网络状态或联系管理员"
                        : msg.Contains("ssl")
                            ? "网络请求失败：SSL连接建立失败，请检查网络环境是否正常"
                            : msg.Contains("call failed") || msg.Contains("post")
                                ? "网络不稳定，请求服务器失败，请在网络状态良好的情况下尝试"
                                : "网络请求失败：请检查网络连接或联系管理员";
        }
    }
    /// <summary>
    /// 异常类型分类（便于扩展和统一管理）
    /// </summary>
    public enum ExceptionCategory
    {
        /// <summary>空对象/空引用</summary>
        NullReference,
        /// <summary>资源加载失败（文件/图片/配置）</summary>
        ResourceLoadFailed,
        /// <summary>文件占用/读写失败</summary>
        FileAccessFailed,
        /// <summary>网络请求异常（502/503/504/SSL等）</summary>
        NetworkError,
        /// <summary>数据解析异常（JSON/XML等）</summary>
        DataParseError,
        /// <summary>权限不足</summary>
        PermissionDenied,
        /// <summary>未知异常</summary>
        Unknown
    }
}
