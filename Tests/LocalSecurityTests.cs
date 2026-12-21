using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Hosting;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Logging;
using System.Net;
using Xunit;

public class LocalSecurityTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    sealed class Capture : ILogger<LocalSecurity>
    {
        public string Message;
        public IDisposable BeginScope<TState>(TState state) => null;
        public bool IsEnabled(LogLevel level) => true;
        public void Log<TState>(LogLevel level, EventId id, TState state, Exception error, Func<TState, Exception, string> format)
        {
            Assert.Null(error);
            Message = format(state, error);
        }
    }

    [Theory]
    [InlineData("localhost", "https://localhost:5173", 200)]
    [InlineData("127.0.0.1:5050", "http://127.0.0.1", 200)]
    [InlineData("[::1]", "http://[::1]:5173", 200)]
    [InlineData("example.invalid", null, 403)]
    [InlineData("localhost", "null", 403)]
    [InlineData("localhost", "https://localhost.example.invalid", 403)]
    public async Task SwaggerIsLocal(string host, string origin, int status)
    {
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/swagger/v1/swagger.json");
        request.Headers.Host = host;
        if (origin != null) request.Headers.Add("Origin", origin);
        using var response = await client.SendAsync(request);
        Assert.Equal(status, (int)response.StatusCode);
        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Fact]
    public async Task RemotePeerCannotClaimLoopback()
    {
        var ctx = new DefaultHttpContext();
        ctx.Connection.RemoteIpAddress = IPAddress.Parse("192.0.2.10");
        ctx.Request.Host = new HostString("localhost");
        ctx.Request.Headers["X-Forwarded-For"] = "127.0.0.1";
        await new LocalSecurity(_ => throw new InvalidOperationException(), new Capture()).InvokeAsync(ctx);
        Assert.Equal(403, ctx.Response.StatusCode);
    }

    [Fact]
    public async Task ExceptionAndRequestValuesStayPrivate()
    {
        var log = new Capture();
        var ctx = new DefaultHttpContext();
        var marker = Guid.NewGuid().ToString("N");
        ctx.Request.Host = new HostString("localhost");
        ctx.Request.Method = "POST";
        ctx.Request.Headers.Authorization = marker;
        ctx.Request.Path = "/" + marker;
        ctx.Request.QueryString = new QueryString("?q=" + marker);
        ctx.Response.Body = new MemoryStream();
        await new LocalSecurity(_ => throw new InvalidOperationException(marker), log).InvokeAsync(ctx);
        Assert.Equal(500, ctx.Response.StatusCode);
        ctx.Response.Body.Position = 0;
        Assert.DoesNotContain(marker, await new StreamReader(ctx.Response.Body).ReadToEndAsync());
        Assert.DoesNotContain(marker, log.Message);
        Assert.Contains("POST otra 500", log.Message);
        Assert.Contains("Servidor", log.Message);
        Assert.Contains(ctx.Response.Headers["X-Correlation-ID"].Single(), log.Message);
    }

    [Fact]
    public void CancelBeforeRead()
    {
        Assert.Throws<OperationCanceledException>(() => new Analysis([]).Read(null, new CancellationToken(true)));
    }
}

public class LoggingSecurityTests
{
    sealed class Recorder : ILoggerProvider, ILogger
    {
        public readonly System.Collections.Concurrent.ConcurrentQueue<string> Lines = new();
        public ILogger CreateLogger(string category) => this;
        public void Dispose() { }
        public IDisposable BeginScope<TState>(TState state) => null;
        public bool IsEnabled(LogLevel level) => true;
        public void Log<TState>(LogLevel level, EventId id, TState state, Exception error, Func<TState, Exception, string> format)
            => Lines.Enqueue(format(state, error) + error);
    }

    [Theory]
    [InlineData("Development")]
    [InlineData("Production")]
    public async Task NoRequestDataInLogs(string environment)
    {
        var trace = new Recorder();
        using var baseFactory = new WebApplicationFactory<Program>();
        using var app = baseFactory.WithWebHostBuilder(builder => builder.UseEnvironment(environment));
        using var client = app.CreateClient();
        app.Services.GetRequiredService<ILoggerFactory>().AddProvider(trace);
        var marker = Guid.NewGuid().ToString("N");
        client.DefaultRequestHeaders.Add("Authorization", "Bearer " + marker);
        foreach (var (catalog, code) in new[] { ("arca", "10243"), ("sifen", "2441"), ("sii", "RSC"), ("dgi", "E04") })
        {
            string path = "/api/" + catalog + "/errors?q=";
            Assert.NotEmpty(await client.GetFromJsonAsync<CatalogItem[]>(path + code));
            Assert.Empty(await client.GetFromJsonAsync<CatalogItem[]>(path + marker));
            Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync(path + new string('x', 120) + marker)).StatusCode);
            Assert.Contains(trace.Lines, line => line.Contains("GET api/" + catalog + "/errors 200"));
        }
        foreach (var action in new[] { "analyze", "compare" })
        {
            using var data = new MultipartFormDataContent();
            data.Add(new StringContent($"<a>{marker}</a>"), "original", marker + ".xml");
            if (action == "compare") data.Add(new StringContent("<a/>"), "compared", "demo.xml");
            using var response = await client.PostAsync("/api/xml/" + action, data);
            response.EnsureSuccessStatusCode();
            Assert.Contains(trace.Lines, line => line.Contains("POST api/xml/" + action + " 200") && line.Contains(response.Headers.GetValues("X-Correlation-ID").Single()));
        }
        Assert.DoesNotContain(trace.Lines, line => line.Contains(marker) || line.Contains("?q="));
    }
}
