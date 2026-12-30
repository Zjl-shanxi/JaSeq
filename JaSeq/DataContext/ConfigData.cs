using System;
using System.Reflection;

namespace JaSeq.DataContext;

public class ConfigData
{
    public static string InitFilePath = GetSystemPath() + "/Config/SystemFile.ini";


    private static string GetSystemPath()
    {
        // 获取当前执行的目录  
        string baseDirectory;
        if (Assembly.GetEntryAssembly()?.GetName().Name.StartsWith("JaSeq.Browser") ?? false)
        {
            // 对于 Web 应用，使用 AppContext.BaseDirectory  
            baseDirectory = AppContext.BaseDirectory;
        }
        else
        {
            baseDirectory = Environment.CurrentDirectory;
        }

        // 检测是否在 Web 应用程序中  
        // 你可以根据你的环境来调整这个逻辑  
        return baseDirectory;
    }
}