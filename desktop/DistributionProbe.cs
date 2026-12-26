#if DISTRIBUTION_TEST
using System.Reflection;

namespace Toolkit;

// Solo se compila para las dos versiones descartables del runner Windows.
internal sealed partial class ToolkitWindow
{
    private sealed class Fixture(string directory) : HttpMessageHandler
    {
        public bool Damage { get; set; } = true;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            var name = Path.GetFileName(request.RequestUri!.AbsolutePath);
            HttpContent content = Damage && name.EndsWith(".nupkg")
                ? new ByteArrayContent([1, 2, 3])
                : new StreamContent(File.OpenRead(Path.Combine(directory, name)));
            return Task.FromResult(new HttpResponseMessage { Content = content });
        }
    }

    private async Task RunProbeAsync()
    {
        var directory = Path.Combine(profile, "probe");
        try
        {
            var web = browser.CoreWebView2;
            await web.ExecuteScriptAsync("""
                (async () => {
                  const file = await (await fetch('/examples/arca-factura.xml')).blob();
                  for (const action of ['analyze','compare']) {
                    const body = new FormData();
                    body.append('original',file,'a.xml');
                    if(action==='compare') body.append('compared',file,'b.xml');
                    const response = await fetch('/api/xml/'+action,{method:'POST',body});
                    const data = await response.json();
                    if(!response.ok || !(action==='compare'?data.rows?.length:data.authority==='ARCA')) throw Error();
                  }
                  window.apiReady=true;
                })()
                """);
            for (int i = 0; ; i++)
            {
                if (await web.ExecuteScriptAsync("!!(window.apiReady && document.querySelector('#root *'))") == "true") break;
                if (i >= 100) throw new TimeoutException();
                await Task.Delay(200);
            }
            if (Version == "0.0.2")
            {
                if (await web.ExecuteScriptAsync("localStorage.theme") != "\"dark\"") throw new InvalidDataException();
                File.WriteAllText(Path.Combine(directory, "updated"), Version);
                Close();
                return;
            }
            if (Version != "0.0.1") throw new InvalidOperationException();
            await web.ExecuteScriptAsync("document.documentElement.classList.add('dark')");
            for (var i = 0; i < 50 && (!File.Exists(Preference) || File.ReadAllText(Preference) != "dark"); i++) await Task.Delay(100);
            using var reader = new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("updates.pem")!);
            var fixture = new Fixture(directory);
            using var client = new HttpClient(fixture);
            var updates = new Updates(new SignedSource(reader.ReadToEnd(), client, lifetime.Token));
            var info = await updates.CheckForUpdatesAsync() ?? throw new InvalidOperationException();
            bool rejected = false;
            try { await updates.Prepare(info, lifetime.Token); }
            catch (Exception) { rejected = true; }
            if (!rejected) throw new InvalidDataException();
            fixture.Damage = false;
            await updates.Prepare(info, lifetime.Token);
            updates.WaitExitThenApplyUpdates(info.TargetFullRelease, silent: true, restart: true);
            Close();
        }
        catch (Exception ex)
        {
            File.WriteAllText(Path.Combine(directory, "failed"), Version + " " + ex.GetType().Name);
            Close();
        }
    }
}
#endif
