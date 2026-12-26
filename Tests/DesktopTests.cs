using System.Net;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Http;
using Toolkit;
using Xunit;

public class DesktopTests
{
    [Fact]
    public async Task LocalSessionStartsAndReleasesPort()
    {
        await using var app = ToolkitHost.Create([], new DesktopSession());
        await app.StartAsync();
        var uri = new Uri(Assert.Single(app.Urls));
        Assert.Equal("127.0.0.1", uri.Host);
        Assert.True(uri.Port > 0);
        using var client = new HttpClient(new HttpClientHandler { UseProxy = false }) { BaseAddress = uri };
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/swagger/v1/swagger.json")).StatusCode);
        Assert.True((await client.GetAsync("/api/arca/errors?q=10037")).IsSuccessStatusCode);
        client.DefaultRequestHeaders.Add("Origin", "http://localhost:5173");
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/arca/errors")).StatusCode);
        await app.StopAsync();
        await Assert.ThrowsAsync<HttpRequestException>(() => client.GetAsync("/"));
    }

    [Fact]
    public async Task RestartWaitsForAnalysis()
    {
        var session = new DesktopSession();
        var request = new DefaultHttpContext();
        request.Request.Host = new HostString("127.0.0.1", 12345);
        request.Connection.LocalPort = 12345;
        request.Request.Path = "/api/xml/analyze";
        await session.Handle(request, _ => { Assert.False(session.TryStop()); return Task.CompletedTask; });
        Assert.True(session.TryStop());
        await session.Handle(request, _ => throw new Exception());
        Assert.Equal(503, request.Response.StatusCode);
        session.Resume();
        await session.Handle(request, _ => Task.CompletedTask);
    }

    [Fact]
    public void OnlyPinnedSignerCanChangeMetadata()
    {
        using var signer = RSA.Create(3072);
        var key = signer.ExportSubjectPublicKeyInfoPem();
        var feed = "version 1"u8.ToArray();
        var signature = signer.SignData(feed, HashAlgorithmName.SHA256, RSASignaturePadding.Pss);
        Trust.VerifyFeed(key, feed, signature);
        feed[0] ^= 1;
        Assert.Throws<CryptographicException>(() => Trust.VerifyFeed(key, feed, signature));
    }

    [Theory]
    [InlineData("abc", true)]
    [InlineData("abd", false)]
    [InlineData("ab", false)]
    [InlineData("abcd", false)]
    public async Task SignedPackageDigest(string content, bool valid)
    {
        var digest = Convert.ToHexString(SHA256.HashData("abc"u8));
        using var input = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(content));
        Task Copy() => Trust.CopyVerified(input, Stream.Null, 3, digest, default);
        if (valid) await Copy();
        else if (content.Length > 3) await Assert.ThrowsAsync<InvalidDataException>(Copy);
        else await Assert.ThrowsAsync<CryptographicException>(Copy);
    }
}
