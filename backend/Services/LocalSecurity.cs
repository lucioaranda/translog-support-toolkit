using Microsoft.AspNetCore.RateLimiting;
using System.Diagnostics;
using System.Net;
using System.Text.RegularExpressions;

public sealed class LocalSecurity(RequestDelegate next, ILogger<LocalSecurity> log)
{
    const string Hosts = @"(?:localhost|127\.0\.0\.1|\[::1\])";
    static bool Local(string value, bool url) => Regex.IsMatch(value,
        @"\A" + (url ? "https?://" : "") + Hosts + @"(?::[0-9]{1,5})?\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public static void Configure(WebApplicationBuilder builder)
    {
        var config = builder.Configuration;
        var urls = config["urls"] ?? "http://localhost:5050";
        if ((config["Security:Mode"] ?? "Local") != "Local" ||
            urls.Split(';').Any(url => !Local(url, true)) ||
            config.GetSection("Kestrel:Endpoints").Exists() ||
            !string.IsNullOrEmpty(config["HTTP_PORTS"]) || !string.IsNullOrEmpty(config["HTTPS_PORTS"]) ||
            string.Equals(config["FORWARDEDHEADERS_ENABLED"], "true", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Solo modo Local. Use --urls con localhost, 127.0.0.1 o [::1], sin endpoints alternativos ni reenvío de cabeceras.");
        builder.WebHost.UseUrls(urls.Split(';'));
        // Evitar que una recarga de configuración agregue otra interfaz.
        builder.WebHost.ConfigureKestrel(o => o.Configure(new ConfigurationBuilder().Build(), reloadOnChange: false));
        builder.Logging.ClearProviders().AddSimpleConsole(o => o.IncludeScopes = false);
        builder.Services.PostConfigure<LoggerFilterOptions>(options =>
        {
            options.Rules.Clear();
            options.MinLevel = LogLevel.Information;
            options.Rules.Add(new(null, null, null, (_, category, _) =>
                category is nameof(LocalSecurity) or "Microsoft.Hosting.Lifetime"));
        });
        builder.Services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = 429;
            options.AddConcurrencyLimiter("xml", limiter =>
            {
                limiter.PermitLimit = Math.Clamp(Environment.ProcessorCount, 2, 4);
                limiter.QueueLimit = 0;
            });
        });
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var request = context.Request;
        var remote = context.Connection.RemoteIpAddress;
        var id = Guid.NewGuid().ToString("N");
        var start = Stopwatch.GetTimestamp();
        var route = (context.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText ?? "otra";
        var method = request.Method is "GET" or "POST" or "OPTIONS" or "HEAD" ? request.Method : "otro";
        var operation = route.Contains("xml/") ? "XML" : route.Contains("/errors") ? "Catálogo" : "Otro";
        int? failure = null;
        try
        {
            if ((remote != null && !IPAddress.IsLoopback(remote)) || !Local(request.Host.Value ?? "", false)
                || (request.Headers.TryGetValue("Origin", out var origin) && !Local(origin.ToString(), true))
                || request.Headers["Sec-Fetch-Site"] == "cross-site")
            {
                context.Response.StatusCode = 403;
                return;
            }
            context.Response.Headers["X-Correlation-ID"] = id;
            context.RequestAborted.ThrowIfCancellationRequested();
            await next(context);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            failure = context.RequestAborted.IsCancellationRequested ? 499 :
                ex is BadHttpRequestException bad ? bad.StatusCode : 500;
            if (context.Response.HasStarted || failure == 499) context.Abort();
            else
            {
                context.Response.Clear();
                context.Response.StatusCode = failure.Value;
                context.Response.Headers["X-Correlation-ID"] = id;
                await context.Response.WriteAsync("No se pudo procesar la solicitud.");
            }
        }
        finally
        {
            var status = failure ?? context.Response.StatusCode;
            var category = status switch { 499 => "Cancelación", 429 => "Concurrencia", >= 500 => "Servidor", >= 400 => "Solicitud", _ => "OK" };
            log.LogInformation("{Method} {Route} {Status} {ElapsedMs} ms {CorrelationId} {Operation} {Category}",
                method, route, status, Stopwatch.GetElapsedTime(start).TotalMilliseconds, id, operation, category);
        }
    }
}
