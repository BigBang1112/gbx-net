using GBX.NET.Crypto;
using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace GbxCLI.Commands;

/// <summary>
/// The <c>encrypt</c> and <c>decrypt</c> commands for CRY (text, such as shaders) and MUX (music) files.
/// </summary>
internal static class EncryptionCommand
{
    private const string CryExtension = ".cry";
    private const string MuxExtension = ".mux";

    public static async Task RunAsync(IEnumerator<string> args, CliContext context, bool encrypt)
    {
        var command = encrypt ? "encrypt" : "decrypt";
        var inputs = new List<string>();
        string? outputPath = null;
        var backup = true;

        while (args.MoveNext())
        {
            switch (args.Current)
            {
                case "-h" or "--help":
                    await CliHelp.WriteCommandAsync(context.Console, command);
                    return;
                case "-o" or "--output":
                    outputPath = outputPath is null ? args.NextValue("--output") : throw new ArgumentException("Output can only be specified once.");
                    break;
                case "--no-backup":
                    backup = false;
                    break;
                case var arg when arg.StartsWith('-') && !File.Exists(arg):
                    throw ArgumentExtensions.Unexpected(command, arg);
                case var arg:
                    inputs.Add(arg);
                    break;
            }
        }

        if (inputs.Count == 0 || inputs.Any(string.IsNullOrWhiteSpace))
        {
            throw ArgumentExtensions.MissingInput(command);
        }

        if (inputs is [var input] && !GbxBatch.IsBatch(input))
        {
            await RunFileAsync(input, outputPath, encrypt, backup, writtenPaths: null, context);
            return;
        }

        if (outputPath is not null)
        {
            throw new ArgumentException("-o can only be used with one input file. Many files are written beside their inputs.");
        }

        await RunFilesAsync([.. inputs.SelectMany(path => FindFiles(path, encrypt))], encrypt, backup, context);
    }

    private static async Task RunFilesAsync(IReadOnlyList<string> paths, bool encrypt, bool backup, CliContext context)
    {
        // Such as Song.ogg and Song.oga, which would both be written to Song.mux
        var writtenPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var failed = 0;

        foreach (var path in paths)
        {
            context.CancellationToken.ThrowIfCancellationRequested();

            try
            {
                await RunFileAsync(path, outputPath: null, encrypt, backup, writtenPaths, context);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                failed++;
                await context.Console.WriteLineAsync(CliConsole.Escape($"{path}: {exception.GetType().Name}: {exception.Message.ReplaceLineEndings(" ")}"));
            }
        }

        var operation = encrypt ? "encrypted" : "decrypted";
        await context.Console.WriteLineAsync($"{paths.Count - failed} files {operation}; {failed} failed.");

        if (failed > 0)
        {
            throw new IOException($"{failed} files could not be {operation}.");
        }
    }

    private static async Task RunFileAsync(string inputPath, string? outputPath, bool encrypt, bool backup, HashSet<string>? writtenPaths, CliContext context)
    {
        var data = await File.ReadAllBytesAsync(inputPath, context.CancellationToken);

        var (result, defaultPath) = encrypt
            ? await EncryptAsync(data, inputPath, outputPath, context.CancellationToken)
            : await DecryptAsync(data, inputPath, context.CancellationToken);

        outputPath ??= defaultPath;

        if (writtenPaths?.Add(Path.GetFullPath(outputPath)) is false)
        {
            throw new IOException($"'{outputPath}' was already written from another file.");
        }

        var backupPath = await OutputFile.WriteAsync(outputPath, async (destination, cancellationToken) => await destination.WriteAsync(result, cancellationToken), backup, context.CancellationToken);

        await context.Console.WriteLineAsync($"{CliConsole.Written}Written:{CliConsole.Reset} {CliConsole.Escape(outputPath)}");

        if (backupPath is not null)
        {
            await context.Console.WriteLineAsync($"{CliConsole.Written}Backup:{CliConsole.Reset} {CliConsole.Escape(backupPath)}");
        }
    }

    /// <summary>
    /// A folder or pattern only selects files that make sense for the command, so decrypted files can stay beside the encrypted ones.
    /// </summary>
    private static IEnumerable<string> FindFiles(string path, bool encrypt)
    {
        if (!GbxBatch.IsBatch(path))
        {
            return [path];
        }

        if (encrypt && Directory.Exists(path))
        {
            throw new ArgumentException($"'{path}' is a folder. Select the files to encrypt with a pattern, such as {Path.Combine(path, "*.ogg")}.");
        }

        var files = GbxBatch.FindDiskFiles(path)
            .Select(file => file.FullPath)
            .Where(file => HasEncryptedExtension(file) != encrypt)
            .ToArray();

        return files.Length > 0 ? files : throw new FileNotFoundException($"No files to {(encrypt ? "encrypt" : "decrypt")} were found in '{path}'.");
    }

    private static async Task<(byte[] Data, string Path)> DecryptAsync(byte[] data, string path, CancellationToken cancellationToken)
    {
        using var input = new MemoryStream(data);

        if (IsMux(data))
        {
            using var output = new MemoryStream();
            await using var mux = await Mux.DecryptAsync(input, cancellationToken);
            await mux.CopyToAsync(output, cancellationToken);

            var decrypted = output.ToArray();
            return (decrypted, Path.ChangeExtension(path, IsOgg(decrypted) ? ".ogg" : ".bin"));
        }

        if (IsCry(data))
        {
            return (Encoding.Latin1.GetBytes(await Cry.DecryptAsync(input, cancellationToken)), GetDecryptedCryPath(path));
        }

        throw new InvalidDataException($"'{path}' is not an encrypted CRY or MUX file.");
    }

    private static async Task<(byte[] Data, string Path)> EncryptAsync(byte[] data, string path, string? outputPath, CancellationToken cancellationToken)
    {
        if (IsMux(data) || IsCry(data))
        {
            throw new InvalidDataException($"'{path}' is already encrypted.");
        }

        using var output = new MemoryStream();

        if (HasExtension(outputPath, MuxExtension) || (!HasExtension(outputPath, CryExtension) && IsOgg(data)))
        {
            // Disposing the MUX stream would only close the output.
            var mux = await Mux.EncryptAsync(output, RandomNumberGenerator.GetInt32(int.MaxValue), cancellationToken: cancellationToken);
            // The stream encrypts the array that it gets, and nothing uses it afterwards.
            await mux.WriteAsync(data, cancellationToken);

            return (output.ToArray(), Path.ChangeExtension(path, MuxExtension));
        }

        if (HasExtension(outputPath, CryExtension) || IsText(data))
        {
            await Cry.EncryptAsync(output, Encoding.Latin1.GetString(data), cancellationToken);
            return (output.ToArray(), path + CryExtension);
        }

        throw new InvalidDataException($"'{path}' is not text or Ogg audio. Choose the format with -o and a name that ends with .cry or .mux.");
    }

    /// <summary>
    /// Game files keep the original extension, such as <c>Grass.PHlsl.cry</c>. Without one, the text is written as <c>.txt</c>.
    /// </summary>
    private static string GetDecryptedCryPath(string path)
    {
        var decryptedPath = HasExtension(path, CryExtension) ? Path.ChangeExtension(path, null) : path;
        return HasExtension(path, CryExtension) && Path.HasExtension(decryptedPath) ? decryptedPath : decryptedPath + ".txt";
    }

    private static bool HasEncryptedExtension(string path) => HasExtension(path, CryExtension) || HasExtension(path, MuxExtension);

    private static bool HasExtension(string? path, string extension) => extension.Equals(Path.GetExtension(path), StringComparison.OrdinalIgnoreCase);

    private static bool IsMux(ReadOnlySpan<byte> data) => FileSignature.Detect(data) is FileKind.Mux;

    /// <summary>
    /// CRY has no signature. It starts with the decompressed size and the size of the compressed data, which takes the rest of the file.
    /// </summary>
    private static bool IsCry(ReadOnlySpan<byte> data) => data.Length > 8
        && BinaryPrimitives.ReadInt32LittleEndian(data) >= 0
        && BinaryPrimitives.ReadInt32LittleEndian(data[4..]) == data.Length - 8;

    private static bool IsOgg(ReadOnlySpan<byte> data) => data.StartsWith("OggS"u8);

    private static bool IsText(ReadOnlySpan<byte> data)
    {
        foreach (var value in data)
        {
            if (value < ' ' && value is not ((byte)'\t' or (byte)'\n' or (byte)'\r' or (byte)'\f'))
            {
                return false;
            }
        }

        return true;
    }
}
