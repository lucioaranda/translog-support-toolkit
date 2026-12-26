using Velopack;
using Microsoft.Web.WebView2.Core;

namespace Toolkit;

internal static class Launcher
{
    [STAThread]
    static void Main()
    {
        VelopackApp.Build().SetAutoApplyOnStartup(false).Run();
        ApplicationConfiguration.Initialize();
        using var instance = new Mutex(true, @"Local\TranslogSupportToolkit", out bool first);
        if (!first) return;
        try
        {
            Directory.SetCurrentDirectory(AppContext.BaseDirectory);
            CoreWebView2Environment.GetAvailableBrowserVersionString();
            var session = new DesktopSession();
            var host = ToolkitHost.Create([], session);
            try
            {
                host.StartAsync().GetAwaiter().GetResult();
                using var window = new ToolkitWindow(new Uri(host.Urls.Single()), session);
                Application.Run(window);
            }
            finally
            {
                host.StopAsync().GetAwaiter().GetResult();
                host.DisposeAsync().AsTask().GetAwaiter().GetResult();
            }
        }
        catch (WebView2RuntimeNotFoundException)
        {
            MessageBox.Show("Instalá Microsoft Edge WebView2 Runtime Evergreen x64 y volvé a abrir la aplicación.", Application.ProductName);
        }
        catch (Exception)
        {
            MessageBox.Show("No se pudo iniciar el servicio local. Cerrá la aplicación y verificá la instalación y los permisos de usuario.", Application.ProductName);
        }
    }
}
