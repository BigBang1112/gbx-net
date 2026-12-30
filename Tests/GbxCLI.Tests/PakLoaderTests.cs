namespace GbxCLI.Tests;

public class PakLoaderTests
{
    [Test]
    [Arguments("Resource.pak", "087480148E51B70DD83AF2D86F974FEF", "BE3BFB3192A3D3143E0CA1F1DA916C8A")]
    [Arguments("Packs/game.pak", "9A9A3A018B35FC65304247396A894B05", "EB2EA8E276999116DEE4CAC13E97354D")]
    public async Task GetKeys_NameUsedByMoreGames_ReturnsKeyOfEach(string path, string first, string second)
    {
        await Assert.That(PakLoader.GetKeys(path)).IsEquivalentTo([first, second]);
    }

    [Test]
    [Arguments("Skins_StadiumPrestige.pak")]
    [Arguments("ManiaPlanet.pak")]
    [Arguments("ManiaPlanet_2014-04-30.pak")]
    public async Task GetKeys_KnownOrDatedName_ReturnsKey(string path)
    {
        await Assert.That(PakLoader.GetKeys(path)).IsEquivalentTo(["24283C7980351AAB426F880FBA61817C"]);
    }

    [Test]
    public async Task GetKeys_UnknownName_ReturnsNothing()
    {
        await Assert.That(PakLoader.GetKeys("Unknown.pak")).IsEmpty();
    }
}
