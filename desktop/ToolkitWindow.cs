using System.Reflection;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace Toolkit;

internal sealed partial class ToolkitWindow : Form
{
    private readonly WebView2 browser = new() { Dock = DockStyle.Fill, AllowExternalDrop = false };
    private readonly ToolStripButton check = new("Buscar actualizaciones") { Enabled = false };
    private readonly ToolStripLabel status = new();
    private readonly CancellationTokenSource lifetime = new();
    private readonly DesktopSession session;
    private readonly Uri home;
    private readonly string profile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TranslogSupportToolkit.User");
    private string Preference => Path.Combine(profile, "tema");
    private static string Version => Assembly.GetExecutingAssembly().GetName().Version!.ToString(3);

    public ToolkitWindow(Uri url, DesktopSession session)
    {
        this.session = session;
        home = url;
        Text = $"Translog Support Toolkit · {Version}";
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        Size = new Size(1220, 830);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(browser);
        Controls.Add(new ToolStrip(check, status) { GripStyle = ToolStripGripStyle.Hidden });
        check.Click += async (_, _) => await CheckAsync(true);
        Shown += async (_, _) => await StartAsync();
        FormClosing += (_, _) => lifetime.Cancel();
    }

    private async Task StartAsync()
    {
        try
        {
            Directory.CreateDirectory(profile);
            var environment = await CoreWebView2Environment.CreateAsync(null, Path.Combine(profile, "WebView2"));
            await browser.EnsureCoreWebView2Async(environment);
            var web = browser.CoreWebView2;
            var settings = web.Settings;
            settings.AreHostObjectsAllowed = false;
            settings.AreDevToolsEnabled = false;
            settings.AreDefaultContextMenusEnabled = false;
            settings.AreBrowserAcceleratorKeysEnabled = false;
            settings.IsPasswordAutosaveEnabled = false;
            settings.IsGeneralAutofillEnabled = false;
            settings.AreDefaultScriptDialogsEnabled = false;
            web.NewWindowRequested += (_, e) => e.Handled = true;
            web.NavigationStarting += (_, e) => e.Cancel = !home.AbsoluteUri.Equals(e.Uri, StringComparison.Ordinal);
            web.FrameNavigationStarting += (_, e) => e.Cancel = true;
            web.PermissionRequested += (_, e) => e.State = CoreWebView2PermissionState.Deny;
            web.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.All, CoreWebView2WebResourceRequestSourceKinds.All);
            web.WebResourceRequested += (_, e) =>
            {
                if (!e.Request.Uri.StartsWith(home.AbsoluteUri, StringComparison.Ordinal) &&
                    !e.Request.Uri.StartsWith("blob:" + home.AbsoluteUri, StringComparison.Ordinal))
                    e.Response = environment.CreateWebResourceResponse(null, 403, "Forbidden", "");
            };
            // El origen cambia de puerto. Solo se acepta el tema desde la página principal.
            web.WebMessageReceived += (_, e) =>
            {
                if (e.Source != home.AbsoluteUri || e.WebMessageAsJson is not ("\"dark\"" or "\"light\"")) return;
                try { File.WriteAllText(Preference, e.WebMessageAsJson.Trim('"')); }
                catch (Exception) { status.Text = "No se pudo guardar el tema."; }
            };
            var dark = File.Exists(Preference) && File.ReadAllText(Preference) == "dark";
            await web.AddScriptToExecuteOnDocumentCreatedAsync($$"""
                if (location.href === '{{home.AbsoluteUri}}') {
                  localStorage.theme = '{{(dark ? "dark" : "light")}}';
                  document.addEventListener('DOMContentLoaded', () => {
                    const root = document.documentElement;
                    new MutationObserver(() => chrome.webview.postMessage(root.classList.contains('dark') ? 'dark' : 'light'))
                      .observe(root, {attributes:true, attributeFilter:['class']});
                  });
                }
                """);
            web.NavigationCompleted += async (_, e) =>
            {
                if (!e.IsSuccess) { status.Text = "No se pudo cargar la interfaz local. Reiniciá la aplicación."; return; }
#if DISTRIBUTION_TEST
                await RunProbeAsync();
#else
                await CheckAsync(false);
#endif
            };
            web.Navigate(home.AbsoluteUri);
        }
        catch (Exception)
        {
            if (!IsDisposed) MessageBox.Show(this, "No se pudo cargar WebView2. Revisá el runtime y los permisos de la carpeta de usuario.");
            Close();
        }
    }

    private async Task CheckAsync(bool manual)
    {
        check.Enabled = false;
        try
        {
            using var resource = Assembly.GetExecutingAssembly().GetManifestResourceStream("updates.pem");
            if (resource == null) { status.Text = "Edición de prueba sin canal de actualización."; return; }
            using var reader = new StreamReader(resource);
            using var client = new HttpClient { MaxResponseContentBufferSize = 1048576 };
            var updates = new Updates(new SignedSource(reader.ReadToEnd(), client, lifetime.Token));
            if (!updates.IsInstalled) { status.Text = "Actualizaciones disponibles solo tras instalar."; return; }
            status.Text = "Buscando actualizaciones…";
            var info = await updates.CheckForUpdatesAsync();
            if (info == null) { status.Text = "Versión al día."; return; }
            var asset = info.TargetFullRelease;
            status.Text = $"Disponible {asset.Version}. Usá Buscar actualizaciones para ver las notas.";
            if (!manual || MessageBox.Show(this, $"{asset.NotesMarkdown}\n\n¿Descargar la versión {asset.Version}?", Text, MessageBoxButtons.YesNo) != DialogResult.Yes) return;
            status.Text = "Descargando y verificando…";
            await updates.Prepare(info, lifetime.Token);
            lifetime.Token.ThrowIfCancellationRequested();
            status.Text = "Actualización verificada.";
            if (!session.TryStop()) { status.Text = "Terminá el análisis y volvé a buscar la actualización."; return; }
            try
            {
                if (MessageBox.Show(this, "¿Instalar y reiniciar ahora? Se cerrarán los resultados abiertos.", Text, MessageBoxButtons.YesNo) == DialogResult.Yes)
                {
                    updates.WaitExitThenApplyUpdates(asset);
                    Close();
                }
            }
            finally { if (!IsDisposed) session.Resume(); }
        }
        catch (Exception)
        {
            if (!IsDisposed) status.Text = "No se pudo verificar o aplicar la actualización. Podés seguir trabajando sin conexión.";
        }
        finally { if (!IsDisposed) check.Enabled = true; }
    }
}
