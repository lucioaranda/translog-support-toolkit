// Una sesión por ventana. La transición a cierre y el alta de solicitudes son atómicas.
public sealed class DesktopSession
{
    private readonly Lock gate = new();
    private int active;
    private bool stopping;

    public bool TryStop()
    {
        lock (gate)
        {
            if (active != 0) return false;
            return stopping = true;
        }
    }

    public void Resume() { lock (gate) stopping = false; }

    public async Task Handle(HttpContext context, RequestDelegate next)
    {
        string authority = $"127.0.0.1:{context.Connection.LocalPort}";
        if (context.Request.Host.Value != authority ||
            context.Request.Headers.TryGetValue("Origin", out var origin) && origin.ToString() != "http://" + authority)
        {
            context.Response.StatusCode = 403;
            return;
        }
        context.Response.Headers.ContentSecurityPolicy = "default-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' data:; object-src 'none'; frame-ancestors 'none'; base-uri 'none'; form-action 'none'";
        context.Response.Headers.CacheControl = "no-store";
        if (!context.Request.Path.StartsWithSegments("/api/xml")) { await next(context); return; }
        lock (gate)
        {
            if (stopping) { context.Response.StatusCode = 503; return; }
            active++;
        }
        try { await next(context); }
        finally { lock (gate) active--; }
    }
}
