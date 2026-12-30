using System.Runtime.InteropServices.JavaScript;
using System.Runtime.Versioning;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Browser;
using JaSeq;

internal sealed partial class Program
{
    private static async Task Main(string[] args)
    {

        await JSHost.ImportAsync("dataJs.js", "../dataJs.js");
        await BuildAvaloniaApp()
            .WithFont_SourceHanSansCN()
            .StartBrowserAppAsync("out");
    } 

    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>();
}
