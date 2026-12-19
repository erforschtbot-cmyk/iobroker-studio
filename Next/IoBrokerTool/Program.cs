using Avalonia;
using System;

namespace IoBrokerTool;

internal static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        if (args is ["--studio-apply", var pid, var version])
        {
            Services.StudioUpdate.Apply(pid, version);
            return;
        }
        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .WithInterFont()
            .LogToTrace();
}
