using GBX.NET.LZO;

namespace GBX.NET.Crypto.Tests;

public class CryTests
{
    [Test]
    public async Task EncryptAndDecrypt_Latin1Text_KeepsEveryCharacter()
    {
        Gbx.LZO = new Lzo();
        var contents = string.Concat(Enumerable.Range(0, 256).Select(i => (char)i));

        using var stream = new MemoryStream();
        Cry.Encrypt(stream, contents);
        stream.Position = 0;

        await Assert.That(Cry.Decrypt(stream)).IsEqualTo(contents);
    }
}
