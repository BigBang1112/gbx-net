using GBX.NET.Attributes;
using GBX.NET.Components;
using GBX.NET.Engines.GameData;
using GBX.NET.Engines.Plug;
using GBX.NET.Serialization;
using System.Reflection;

namespace GBX.NET.Tests.Unit.Engines.GameData;

[Category("Unit")]
public class CGameItemModelChunkTests
{
    [Test]
    [Arguments(CGameItemModel.EItemType.Undefined, 0, true)]
    [Arguments(CGameItemModel.EItemType.Undefined, 1, true)]
    [Arguments(CGameItemModel.EItemType.Undefined, 2, true)]
    [Arguments(CGameItemModel.EItemType.Undefined, 3, true)]
    [Arguments(CGameItemModel.EItemType.Undefined, 4, true)]
    [Arguments(CGameItemModel.EItemType.Undefined, 5, true)]
    [Arguments(CGameItemModel.EItemType.Undefined, 6, true)]
    [Arguments(CGameItemModel.EItemType.Undefined, 7, true)]
    [Arguments(CGameItemModel.EItemType.Ornament, 8, true)]
    [Arguments(CGameItemModel.EItemType.Ornament, 9, false)]
    [Arguments(CGameItemModel.EItemType.PickUp, 8, true)]
    [Arguments(CGameItemModel.EItemType.PickUp, 9, false)]
    [Arguments(CGameItemModel.EItemType.Spot, 8, true)]
    [Arguments(CGameItemModel.EItemType.Spot, 9, false)]
    [Arguments(CGameItemModel.EItemType.Vehicle, 9, true)]
    [Arguments(CGameItemModel.EItemType.Vehicle, 10, false)]
    [Arguments(CGameItemModel.EItemType.EntitySpawner, 11, true)]
    [Arguments(CGameItemModel.EItemType.EntitySpawner, 12, false)]
    [Arguments(CGameItemModel.EItemType.Block, 0, false)]
    [Arguments(CGameItemModel.EItemType.Block, 8, false)]
    [Arguments(CGameItemModel.EItemType.Block, 13, false)]
    [Arguments(CGameItemModel.EItemType.Block, 15, false)]
    [Arguments(CGameItemModel.EItemType.Block, 16, false)]
    public async Task ReadWrite_Chunk2E002019_ReadsNativeLayoutAtItemTypeAndVersionBoundaries(CGameItemModel.EItemType itemType, int version, bool legacyModels)
    {
        var refTable = new GbxRefTable();
        var phyFile = new GbxRefTableFile(refTable, 0, true, "Physics.Gbx");
        var visFile = new GbxRefTableFile(refTable, 0, true, "Visual.Gbx");
        var phyCustomFile = new GbxRefTableFile(refTable, 0, true, "PhysicsCustom.Gbx");
        var visCustomFile = new GbxRefTableFile(refTable, 0, true, "VisualCustom.Gbx");
        var editionFile = new GbxRefTableFile(refTable, 0, true, "Edition.Gbx");
        var materialFile = new GbxRefTableFile(refTable, 0, true, "Material.Gbx");
        using var stream = new MemoryStream();
        using (var writer = new GbxWriter(stream))
        {
            writer.Write(version);
            if (legacyModels)
            {
                writer.Write(1);
                writer.Write(2);
            }
            if (version == 1) writer.Write(-1);
            if (version >= 3) writer.WriteIdAsString("Weapon");
            if (version >= 4) writer.Write(5);
            if (version >= 5) writer.Write(6);
            if (version >= 6) writer.Write(0);
            if (version >= 7) writer.Write((int)CGameItemModel.EDefaultCam.Behind);
            if (version >= 8) writer.Write(3);
            if (version >= 13) writer.Write(-1);
            if (version >= 15) writer.Write(4);
            if (version >= 16) writer.Write(-1);
            writer.Write(0x11223344);
        }

        stream.Position = 0;
        using var reader = new GbxReader(stream);
        reader.LoadRefTable(new Dictionary<int, GbxRefTableNode>
        {
            [1] = phyFile, [2] = visFile, [3] = editionFile, [4] = materialFile, [5] = phyCustomFile, [6] = visCustomFile
        });
        using var rw = new GbxReaderWriter(reader);
        var node = new CGameItemModel { ItemType = itemType };
        var chunk = new CGameItemModel.Chunk2E002019();
        chunk.ReadWrite(node, rw);

        await Assert.That(chunk.Version).IsEqualTo(version);
        await Assert.That(node.References.PhyModel.File).IsEqualTo(legacyModels ? phyFile : null);
        await Assert.That(node.References.VisModel.File).IsEqualTo(legacyModels ? visFile : null);
        await Assert.That(node.References.PhyModelCustom.File).IsEqualTo(version >= 4 ? phyCustomFile : null);
        await Assert.That(node.References.VisModelCustom.File).IsEqualTo(version >= 5 ? visCustomFile : null);
        await Assert.That(node.DefaultWeaponName).IsEqualTo(version >= 3 ? "Weapon" : null);
        if (version >= 6) await Assert.That(node.Actions).IsEmpty();
        await Assert.That(node.DefaultCam).IsEqualTo(version >= 7 ? CGameItemModel.EDefaultCam.Behind : default);
        await Assert.That(node.References.EntityModelEdition.File).IsEqualTo(version >= 8 ? editionFile : null);
        await Assert.That(node.EntityModel).IsNull();
        await Assert.That(node.References.MaterialModifier.File).IsEqualTo(version >= 15 ? materialFile : null);
        await Assert.That(reader.ReadInt32()).IsEqualTo(0x11223344);
        await Assert.That(stream.Position).IsEqualTo(stream.Length);
    }

    [Test]
    [Arguments(9, true)]
    [Arguments(12, false)]
    public async Task ReadWrite_Chunk2E002019_WritesCustomModelsSeparatelyFromLegacyModels(int version, bool legacyModels)
    {
        var node = new CGameItemModel
        {
            ItemType = CGameItemModel.EItemType.Vehicle,
            DefaultWeaponName = "Weapon",
            PhyModelCustom = new CPlugVehiclePhyModelCustom()
        };
        using var saved = new MemoryStream();
        using (var writer = new GbxWriter(saved))
        using (var rw = new GbxReaderWriter(writer))
        {
            new CGameItemModel.Chunk2E002019 { Version = version }.ReadWrite(node, rw);
        }

        saved.Position = 0;
        using var reader = new GbxReader(saved);
        await Assert.That(reader.ReadInt32()).IsEqualTo(version);
        if (legacyModels)
        {
            await Assert.That(reader.ReadInt32()).IsEqualTo(-1);
            await Assert.That(reader.ReadInt32()).IsEqualTo(-1);
        }
        await Assert.That(reader.ReadIdAsString()).IsEqualTo("Weapon");
        await Assert.That(reader.ReadNodeRef<CPlugVehiclePhyModelCustom>()).IsNotNull();
        await Assert.That(reader.ReadInt32()).IsEqualTo(-1);
    }

    [Test]
    public async Task ReadWrite_Chunk2E002019_RejectsBlockWithoutEditionModel()
    {
        using var stream = new MemoryStream();
        using var writer = new GbxWriter(stream);
        using var rw = new GbxReaderWriter(writer);
        var node = new CGameItemModel { ItemType = CGameItemModel.EItemType.Block };

        var exception = Assert.Throws<InvalidDataException>(() => new CGameItemModel.Chunk2E002019 { Version = 8 }.ReadWrite(node, rw));
        await Assert.That(exception.Message).IsEqualTo("EntityModel cannot exist for Block");
    }

    [Test]
    [Arguments(nameof(CGameItemModel.PhyModelCustom), 4)]
    [Arguments(nameof(CGameItemModel.VisModelCustom), 5)]
    [Arguments(nameof(CGameItemModel.DefaultWeaponName), 3)]
    [Arguments(nameof(CGameItemModel.Actions), 6)]
    [Arguments(nameof(CGameItemModel.DefaultCam), 7)]
    [Arguments(nameof(CGameItemModel.EntityModelEdition), 8)]
    [Arguments(nameof(CGameItemModel.EntityModel), 8)]
    [Arguments(nameof(CGameItemModel.VFX), 13)]
    [Arguments(nameof(CGameItemModel.MaterialModifier), 15)]
    public async Task GetCustomAttributes_ModelProperties_ReturnsChunkVersionMetadata(string name, int sinceVersion)
    {
        var attribute = typeof(CGameItemModel).GetProperty(name)!.GetCustomAttributes<AppliedWithChunkAttribute>().Single();
        await Assert.That(attribute.ChunkType).IsEqualTo(typeof(CGameItemModel.Chunk2E002019));
        await Assert.That(attribute.SinceVersion).IsEqualTo(sinceVersion);
        await Assert.That(attribute.UpToVersion).IsNull();
    }
}
