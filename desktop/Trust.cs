using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace Toolkit;

internal static class Trust
{
    public static void VerifyFeed(string publicKey, byte[] feed, byte[] signature)
    {
        using var rsa = RSA.Create();
        rsa.ImportFromPem(publicKey);
        if (rsa.KeySize < 3072 || !rsa.VerifyData(feed, signature, HashAlgorithmName.SHA256, RSASignaturePadding.Pss))
            throw new CryptographicException();
    }

    public static async Task CopyVerified(Stream source, Stream destination, long length, string digest, CancellationToken token)
    {
        if (length is <= 0 or > 536870912 || !Regex.IsMatch(digest, @"\A[a-fA-F0-9]{64}\z"))
            throw new InvalidDataException();
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var buffer = new byte[81920];
        int read;
        while ((read = await source.ReadAsync(buffer, token).ConfigureAwait(false)) > 0)
        {
            length -= read;
            if (length < 0) throw new InvalidDataException();
            hash.AppendData(buffer, 0, read);
            await destination.WriteAsync(buffer.AsMemory(0, read), token).ConfigureAwait(false);
        }
        if (length != 0 || !hash.GetHashAndReset().SequenceEqual(Convert.FromHexString(digest)))
            throw new CryptographicException();
    }
}
