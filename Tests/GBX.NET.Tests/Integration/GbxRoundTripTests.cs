using GBX.NET.Engines.Game;

namespace GBX.NET.Tests.Integration;

[Category("Integration")]
public class GbxRoundTripTests
{
    public static IEnumerable<(string FilePath, GbxCompression Compression, bool Async)> Fixtures()
    {
        foreach (var filePath in TestFiles.GbxFixtures())
        {
            foreach (var compression in new[] { GbxCompression.Uncompressed, GbxCompression.Compressed })
            {
                yield return (filePath, compression, false);
                yield return (filePath, compression, true);
            }
        }
    }

    [Test]
    [MethodDataSource(nameof(Fixtures))]
    public async Task RealFixturesPreserveObjectGraphsAfterSavingAndReparsing(string filePath, GbxCompression compression, bool async)
    {
        // Arrange
        SkipReadOnlyReplay(filePath);
        using var input = File.OpenRead(TestFiles.Gbx(filePath));
        var original = await Parse(input, async);
        original.Header.Basic = original.Header.Basic with { Format = GbxFormat.Binary };
        // Current IDs avoid collisions with chunks that reused older class IDs.
        original.ClassIdRemapMode = ClassIdRemapMode.Latest;
        original.BodyCompression = compression;
        using var saved = new MemoryStream();

        // Act
        original.Save(saved, WriteSettings);
        saved.Position = 0;
        var reparsed = await Parse(saved, async);

        // Assert
        await Assert.That(reparsed.BodyCompression).IsEqualTo(compression);
        await GbxAssert.HaveEqualSerializedData(original, reparsed);
    }

    [Test]
    [MethodDataSource(nameof(Fixtures))]
    public async Task RealFixturesProduceStableBytesAfterRoundTrip(string filePath, GbxCompression compression, bool async)
    {
        // Arrange
        SkipReadOnlyReplay(filePath);
        using var input = File.OpenRead(TestFiles.Gbx(filePath));
        var original = await Parse(input, async);
        original.Header.Basic = original.Header.Basic with { Format = GbxFormat.Binary };
        original.ClassIdRemapMode = ClassIdRemapMode.Latest;
        original.BodyCompression = compression;
        using var firstSave = new MemoryStream();
        original.Save(firstSave, WriteSettings);
        firstSave.Position = 0;
        var reparsed = await Parse(firstSave, async);
        using var secondSave = new MemoryStream();

        // Act
        reparsed.Save(secondSave, WriteSettings);

        // Assert
        await GbxAssert.HaveEqualSavedBytes(firstSave.ToArray(), secondSave.ToArray());
    }

    [Test]
    [Arguments("CGameItemModel/CGameItemModel MP4 004.Item.Gbx", false)] // 0x019 v12 with PhyModelCustom
    [Arguments("CGameItemModel/CGameItemModel MP4 004.Item.Gbx", true)]
    [Arguments("CGameItemModel/CGameItemModel MP4 005.Item.Gbx", false)] // 0x019 v9 with PhyModelCustom
    [Arguments("CGameItemModel/CGameItemModel MP4 005.Item.Gbx", true)]
    [Arguments("CGameItemModel/CGameItemModel MP4 006.Item.Gbx", false)] // Embedded icon
    [Arguments("CGameItemModel/CGameItemModel MP4 006.Item.Gbx", true)]
    public async Task RealFixturesPreserveOriginalBytesAfterSaving(string filePath, bool async)
    {
        // Arrange
        var originalBytes = await File.ReadAllBytesAsync(TestFiles.Gbx(filePath));
        using var input = new MemoryStream(originalBytes);
        var gbx = await Parse(input, async);
        using var saved = new MemoryStream();

        // Act
        gbx.Save(saved, WriteSettings);

        // Assert
        await GbxAssert.HaveEqualSavedBytes(originalBytes, saved.ToArray());
    }

    private static GbxWriteSettings WriteSettings => new() { Logger = new TestLogger() };

    private static async Task<Gbx> Parse(Stream stream, bool async)
    {
        var settings = new GbxReadSettings
        {
            Logger = new TestLogger(),
            SafeSkippableChunks = false,
            IgnoreExceptionsInBody = false
        };

        var gbx = async ? await Gbx.ParseAsync(stream, settings) : Gbx.Parse(stream, settings);
        await Assert.That(gbx.Node).IsNotNull();
        await Assert.That(gbx.Body.Exception).IsNull();
        return gbx;
    }

    private static void SkipReadOnlyReplay(string filePath)
    {
        if (filePath.StartsWith("CGameCtnReplayRecord/", StringComparison.Ordinal)
            && !new CGameCtnReplayRecord().IsWriteSupported)
        {
            Skip.Test("CGameCtnReplayRecord writing is disabled. Replay fixtures retain parsing coverage in GbxFixtureTests.");
        }
    }
}
