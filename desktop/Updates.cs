using System.Text;
using System.Text.RegularExpressions;
using Velopack;
using Velopack.Logging;
using Velopack.Sources;

namespace Toolkit;

// El servidor no controla ni la raíz de confianza ni la ubicación de descarga.
internal sealed class SignedSource(string key, HttpClient client, CancellationToken lifetime) : IUpdateSource
{
    private const string Releases = "https://github.com/lucioaranda/translog-support-toolkit/releases/";
    public async Task<VelopackAssetFeed> GetReleaseFeed(IVelopackLogger logger, string? appId, string channel, Guid? stagingId, VelopackAsset? latestLocalRelease)
    {
        const string url = Releases + "latest/download/releases.win.json";
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(lifetime);
        timeout.CancelAfter(TimeSpan.FromSeconds(15));
        var bytes = await client.GetByteArrayAsync(url, timeout.Token);
        var signature = await client.GetByteArrayAsync(url + ".sig", timeout.Token);
        Trust.VerifyFeed(key, bytes, signature);
        var feed = VelopackAssetFeed.FromJson(Encoding.UTF8.GetString(bytes));
        if (feed.Assets is not [var asset] || asset.PackageId != "TranslogSupportToolkit" ||
            asset.Type != VelopackAssetType.Full || !Regex.IsMatch(asset.Version.ToString(), @"\A[0-9]+\.[0-9]+\.[0-9]+\z") ||
            asset.FileName != $"TranslogSupportToolkit-{asset.Version}-full.nupkg" ||
            asset.SHA256?.Length != 64) throw new InvalidDataException();
        return feed;
    }

    public async Task DownloadReleaseEntry(IVelopackLogger logger, VelopackAsset asset, string localFile, Action<int> progress, CancellationToken cancelToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancelToken, lifetime);
        timeout.CancelAfter(TimeSpan.FromMinutes(10));
        using var response = await client.GetAsync($"{Releases}download/v{asset.Version}/{asset.FileName}", HttpCompletionOption.ResponseHeadersRead, timeout.Token);
        response.EnsureSuccessStatusCode();
        await using var input = await response.Content.ReadAsStreamAsync(timeout.Token);
        await using var output = File.Create(localFile);
        await Trust.CopyVerified(input, output, asset.Size, asset.SHA256, timeout.Token);
    }
}

internal sealed class Updates(SignedSource source) : UpdateManager(source, new UpdateOptions { AllowVersionDowngrade = false })
{
    public async Task Prepare(UpdateInfo info, CancellationToken token)
    {
        if (info.TargetFullRelease.Version <= CurrentVersion) throw new InvalidOperationException();
        await DownloadUpdatesAsync(info, cancelToken: token);
        // Velopack puede reutilizar una descarga en caché. Comprobarla también.
        try { await VerifyPackageChecksumAsync(info.TargetFullRelease); }
        catch (Velopack.Exceptions.ChecksumFailedException error)
        {
            // Solo se descarta la copia de la versión futura. Permitir una descarga limpia al reintentar.
            File.Delete(error.FilePath);
            throw;
        }
    }
}
