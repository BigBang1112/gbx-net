namespace GBX.NET.Crypto.Tests;

public class MuxTests
{
    private static readonly byte[] contents = [.. Enumerable.Range(0, 10_000).Select(i => (byte)(i * 7))];

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task EncryptAndDecrypt_FileName_ReturnsOpenStreamThatClosesFile(bool useAsync)
    {
        var fileName = Path.GetTempFileName();

        try
        {
            using (var encrypted = useAsync ? await Mux.EncryptAsync(fileName, keySalt: 123) : Mux.Encrypt(fileName, keySalt: 123))
            {
                encrypted.Write([.. contents]);
            }

            using var output = new MemoryStream();

            using (var decrypted = useAsync ? await Mux.DecryptAsync(fileName) : Mux.Decrypt(fileName))
            {
                decrypted.CopyTo(output);
            }

            await Assert.That(output.ToArray().AsSpan().SequenceEqual(contents)).IsTrue();
            await AssertClosedAsync(fileName);
        }
        finally
        {
            File.Delete(fileName);
        }
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Decrypt_InvalidFile_ClosesFile(bool useAsync)
    {
        var fileName = Path.GetTempFileName();

        try
        {
            await File.WriteAllTextAsync(fileName, "not a MUX file");

            await Assert.That(async () =>
            {
                using var stream = useAsync ? await Mux.DecryptAsync(fileName) : Mux.Decrypt(fileName);
            }).Throws<InvalidDataException>();
            await AssertClosedAsync(fileName);
        }
        finally
        {
            File.Delete(fileName);
        }
    }

    private static async Task AssertClosedAsync(string fileName)
    {
        // Fails if the file is still open anywhere
        await using var stream = new FileStream(fileName, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        await Assert.That(stream.CanWrite).IsTrue();
    }
}
