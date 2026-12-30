namespace GbxCLI.Tests;

public class EncryptionCommandTests
{
    private static readonly byte[] ogg = [.. "OggS"u8, .. Enumerable.Range(0, 100_000).Select(i => (byte)(i * 7))];

    // Shaders of the games have comments with Latin-1 characters
    private static readonly byte[] text = [.. "// r"u8, 0xE9, .. "flexion\r\nfloat4 Color;"u8];

    [Test]
    public async Task EncryptAndDecrypt_Ogg_UsesMuxAndRestoresContents()
    {
        using var directory = new TempDirectory();
        var input = directory.Write("Song $1.ogg", ogg);
        var muxPath = directory.Combine("Song $1.mux");

        var encrypt = await CliRun.RunAsync("encrypt", input);
        File.Delete(input);
        var decrypt = await CliRun.RunAsync("decrypt", muxPath);

        await Assert.That(encrypt.ExitCode).IsEqualTo(0);
        await Assert.That(encrypt.Output.Trim()).IsEqualTo($"Written: {muxPath}");
        await Assert.That((await File.ReadAllBytesAsync(muxPath)).AsSpan().StartsWith("NadeoFile"u8)).IsTrue();
        await Assert.That(decrypt.ExitCode).IsEqualTo(0);
        await Assert.That(decrypt.Output.Trim()).IsEqualTo($"Written: {input}");
        await Assert.That((await File.ReadAllBytesAsync(input)).AsSpan().SequenceEqual(ogg)).IsTrue();
    }

    [Test]
    public async Task EncryptAndDecrypt_Text_UsesCryAndKeepsExtensionAndEveryByte()
    {
        using var directory = new TempDirectory();
        var input = directory.Write("Grass.PHlsl", text);

        var encrypt = await CliRun.RunAsync("encrypt", input);
        File.Delete(input);
        var decrypt = await CliRun.RunAsync("decrypt", input + ".cry");

        await Assert.That(encrypt.ExitCode).IsEqualTo(0);
        await Assert.That(encrypt.Output.Trim()).IsEqualTo($"Written: {input}.cry");
        await Assert.That(decrypt.ExitCode).IsEqualTo(0);
        await Assert.That(await File.ReadAllBytesAsync(input)).IsEquivalentTo(text);
    }

    [Test]
    [Arguments("shader.cry", "shader.txt")]
    [Arguments("shader.bin", "shader.bin.txt")]
    public async Task Decrypt_CryWithoutOriginalExtension_WritesTxt(string name, string expected)
    {
        using var directory = new TempDirectory();
        var input = directory.Write("input.txt", text);
        var path = directory.Combine(name);
        await CliRun.RunAsync("encrypt", input, "-o", directory.Combine("temp.cry"));
        File.Move(directory.Combine("temp.cry"), path);

        var run = await CliRun.RunAsync("decrypt", path);

        await Assert.That(run.ExitCode).IsEqualTo(0);
        await Assert.That(await File.ReadAllBytesAsync(directory.Combine(expected))).IsEquivalentTo(text);
    }

    [Test]
    public async Task Encrypt_BinaryFile_NeedsFormatFromOutput()
    {
        using var directory = new TempDirectory();
        byte[] contents = [.. "RIFF"u8, 0, 1, 2, 0xFF];
        var input = directory.Write("sound.wav", contents);
        var muxPath = directory.Combine("sound.mux");

        var rejected = await CliRun.RunAsync("encrypt", input);
        var encrypt = await CliRun.RunAsync("encrypt", input, "-o", muxPath);
        var decrypt = await CliRun.RunAsync("decrypt", muxPath);

        await Assert.That(rejected.ExitCode).IsEqualTo(1);
        await Assert.That(rejected.Error).Contains("is not text or Ogg audio");
        await Assert.That(encrypt.ExitCode).IsEqualTo(0);
        await Assert.That(decrypt.ExitCode).IsEqualTo(0);
        await Assert.That(await File.ReadAllBytesAsync(directory.Combine("sound.bin"))).IsEquivalentTo(contents);
    }

    [Test]
    public async Task Run_WrongDirection_FailsWithoutWriting()
    {
        using var directory = new TempDirectory();
        var input = directory.Write("Song.ogg", ogg);
        await CliRun.RunAsync("encrypt", input);

        var encrypt = await CliRun.RunAsync("encrypt", directory.Combine("Song.mux"));
        var decrypt = await CliRun.RunAsync("decrypt", input);

        await Assert.That(encrypt.ExitCode).IsEqualTo(1);
        await Assert.That(encrypt.Error).Contains("is already encrypted");
        await Assert.That(decrypt.ExitCode).IsEqualTo(1);
        await Assert.That(decrypt.Error).Contains("is not an encrypted CRY or MUX file");
        await Assert.That(Directory.GetFiles(directory.Path)).IsEquivalentTo([input, directory.Combine("Song.mux")]);
    }

    [Test]
    public async Task Decrypt_ExistingOutput_IsKeptAsBackup()
    {
        using var directory = new TempDirectory();
        var input = directory.Write("Song.ogg", ogg);
        await CliRun.RunAsync("encrypt", input);
        await File.WriteAllTextAsync(input, "original");

        var run = await CliRun.RunAsync("decrypt", directory.Combine("Song.mux"));

        await Assert.That(run.ExitCode).IsEqualTo(0);
        await Assert.That(run.Output).Contains($"Backup: {input}.bak");
        await Assert.That(await File.ReadAllTextAsync(input + ".bak")).IsEqualTo("original");
    }

    [Test]
    public async Task Decrypt_Folder_SelectsEncryptedFilesAndReportsFailures()
    {
        using var directory = new TempDirectory();
        await CliRun.RunAsync("encrypt", directory.Write("Files/Song.ogg", ogg), directory.Write("Files/Sub/Grass.PHlsl", text));
        File.Delete(directory.Combine("Files", "Song.ogg"));
        File.Delete(directory.Combine("Files", "Sub", "Grass.PHlsl"));
        directory.Write("Files/broken.mux", "broken"u8.ToArray());
        directory.Write("Files/readme.txt", "ignored"u8.ToArray());

        var run = await CliRun.RunAsync("decrypt", directory.Combine("Files"));

        await Assert.That(run.ExitCode).IsEqualTo(1);
        await Assert.That(run.Output).Contains("2 files decrypted; 1 failed.");
        await Assert.That(run.Error).Contains("1 files could not be decrypted.");
        await Assert.That(File.Exists(directory.Combine("Files", "Song.ogg"))).IsTrue();
        await Assert.That(File.Exists(directory.Combine("Files", "Sub", "Grass.PHlsl"))).IsTrue();
    }

    [Test]
    public async Task Encrypt_Pattern_WritesBesideInputsAndRejectsOutput()
    {
        using var directory = new TempDirectory();
        directory.Write("a.ogg", ogg);
        directory.Write("b.ogg", ogg);

        var rejected = await CliRun.RunAsync("encrypt", directory.Combine("*.ogg"), "-o", directory.Combine("out.mux"));
        var folder = await CliRun.RunAsync("encrypt", directory.Path);
        var run = await CliRun.RunAsync("encrypt", directory.Combine("*.ogg"));

        await Assert.That(rejected.Error).Contains("-o can only be used with one input file.");
        await Assert.That(folder.Error).Contains("is a folder. Select the files to encrypt with a pattern");
        await Assert.That(run.ExitCode).IsEqualTo(0);
        await Assert.That(run.Output).Contains("2 files encrypted; 0 failed.");
        await Assert.That(Directory.GetFiles(directory.Path, "*.mux").Length).IsEqualTo(2);
    }

    [Test]
    [Arguments("Song.ogg", "Song.mux", "MUX")]
    [Arguments("Grass.PHlsl", "Grass.PHlsl.cry", "CRY")]
    public async Task Inspect_EncryptedFile_SuggestsDecrypt(string name, string encryptedName, string format)
    {
        using var directory = new TempDirectory();
        await CliRun.RunAsync("encrypt", directory.Write(name, format == "MUX" ? ogg : text));

        var run = await CliRun.RunAsync("inspect", directory.Combine(encryptedName));

        await Assert.That(run.ExitCode).IsEqualTo(1);
        await Assert.That(run.Error).Contains($"is an encrypted {format} file. Use gbx decrypt to decrypt it.");
    }
}
