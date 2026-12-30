namespace GbxCLI.Tests;

public class PakLoaderTests
{
    [Test]
    public async Task GetKeys_EveryBaseKey_IsBuiltIn()
    {
        var missing = new List<string>();

        foreach (var line in await File.ReadAllLinesAsync(Path.Combine(AppContext.BaseDirectory, "BaseKeys.txt")))
        {
            if (line.Split(' ', StringSplitOptions.RemoveEmptyEntries) is not [var name, var key, ..])
            {
                continue;
            }

            if (!PakLoader.GetKeys(name + ".pak").Contains(key, StringComparer.OrdinalIgnoreCase))
            {
                missing.Add(line);
            }
        }

        await Assert.That(missing).IsEmpty();
    }
}
