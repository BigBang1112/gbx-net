using GBX.NET.Extensions.Exporters;

namespace GBX.NET.Engines.Plug;

public partial class CPlugSolid2Model
{
    private ShadedGeom[]? shadedGeoms;
    private NodeRefList<CPlugVisual>? visuals;
    private string[]? materialIds;
    private NodeRefList<CPlugMaterial>? materials;

    private float[]? lodMaxDistAtFov90;
    private int visCstType;
    private PreLightGen? preLightGenerator;
    private DateTime? fileWriteTime;
    private string? materialsFolderName;
    private Light[]? lights;
    private NodeRefList<CPlugMaterialUserInst>? materialInsts;
    private NodeRefList<CPlugLightUserModel>? lightUserModels;
    private LightInst[]? lightInsts;
    private int damageZone;
    private uint flags;
    private Material[]? customMaterials;
    private BoxAligned[]? boxes;
    private string[]? joints;
    private byte[]? fileImageBytes;

    public ShadedGeom[]? ShadedGeoms { get => shadedGeoms; set => shadedGeoms = value; }
    public NodeRefList<CPlugVisual>? Visuals { get => visuals; set => visuals = value; }
    public CPlugSkel? Skel { get => skelRef?.Resolve(); set => NodeRef.SetEmbedded(ref skelRef, value); }
    public float[]? LodMaxDistAtFov90 { get => lodMaxDistAtFov90; set => lodMaxDistAtFov90 = value; }
    public int VisCstType { get => visCstType; set => visCstType = value; }
    public PreLightGen? PreLightGenerator { get => preLightGenerator; set => preLightGenerator = value; }
    public DateTime? FileWriteTime { get => fileWriteTime; set => fileWriteTime = value; }
    public string? MaterialsFolderName { get => materialsFolderName; set => materialsFolderName = value; }
    public Light[]? Lights { get => lights; set => lights = value; }
    public NodeRefList<CPlugLightUserModel>? LightUserModels { get => lightUserModels; set => lightUserModels = value; }
    public LightInst[]? LightInsts { get => lightInsts; set => lightInsts = value; }
    public int DamageZone { get => damageZone; set => damageZone = value; }
    public uint Flags { get => flags; set => flags = value; }

    public string[]? MaterialIds { get => materialIds; set => materialIds = value; }
    public NodeRefList<CPlugMaterial>? Materials { get => materials; set => materials = value; }
    public NodeRefList<CPlugMaterialUserInst>? MaterialInsts { get => materialInsts; set => materialInsts = value; }
    public Material[]? CustomMaterials { get => customMaterials; set => customMaterials = value; }

    public BoxAligned[]? Boxes { get => boxes; set => boxes = value; }
    public string[]? Joints { get => joints; set => joints = value; }

    [WebpData]
    public byte[]? FileImageBytes { get => fileImageBytes; set => fileImageBytes = value; }

    public void ExportToObj(TextWriter objWriter, TextWriter mtlWriter, int? mergeVerticesDigitThreshold = null, int lod = 0)
    {
        ObjExporter.Export(this, objWriter, mtlWriter, mergeVerticesDigitThreshold, lod);
    }

    public void ExportToObj(string objFilePath, string mtlFilePath, int? mergeVerticesDigitThreshold = null, int lod = 0)
    {
        using var objWriter = new StreamWriter(objFilePath);
        using var mtlWriter = new StreamWriter(mtlFilePath);

        ExportToObj(objWriter, mtlWriter, mergeVerticesDigitThreshold, lod);
    }

    public partial class ShadedGeom
    {
        [Obsolete("Use LodMask instead. Lod will be removed soon.")]
        public int Lod { get => LodMask; set => LodMask = value; }
    }

    public partial class Chunk090BB000 : IVersionable
    {
        public int Version { get; set; }

        public string? U01;
        public float[]? U02;
        public string? U03;
        public string? U04;
        public int U05;
        public string U06 = "";
        public int? U07;
        public BoxAligned[]? U08;
        public string[]? U09;
        public int[]? U10;
        /// <summary>Read and discarded by TM2020. Replaced by <see cref="U20"/> since version 38.</summary>
        public int[]? U11;
        public int[]? U12;
        public int? U13;

        public float? U15;
        public float? U16;
        public string? U17;
        public int? U18;
        public (int, int, int, int, int)[]? U19;
        /// <summary>Identifiers kept by TM2020 since version 38, in place of <see cref="U11"/>. No runtime reader is known.</summary>
        public string[]? U20;
        /// <summary>Read and discarded by TM2020. Only present in version 35.</summary>
        public int? U22;
        /// <summary>Element count of an array that TM2020 cannot read: the game traps when it is above zero.</summary>
        public int? U25;
        /// <summary>Element count of an array that TM2020 cannot read: the game traps when it is above zero.</summary>
        public int? U27;

        public override void ReadWrite(CPlugSolid2Model n, GbxReaderWriter rw)
        {
            rw.VersionInt32(this);
            rw.Id(ref U01);
            rw.ArrayReadableWritable<ShadedGeom>(ref n.shadedGeoms, version: Version);

            if (Version >= 6)
            {
                rw.ListNodeRef_deprec<CPlugVisual>(ref n.visuals!);
            }

            rw.ArrayId(ref n.materialIds!); // MaterialIds

            var materialCount = Version >= 29 ? rw.Int32(n.customMaterials?.Length ?? 0) : 0;

            if (materialCount == 0)
            {
                rw.ListNodeRef_deprec<CPlugMaterial>(ref n.materials!);
            }

            rw.NodeRef(ref n.skelRef);

            if (Version >= 1)
            {
                rw.Array<float>(ref n.lodMaxDistAtFov90);

                if (Version >= 2)
                {
                    rw.Int32(ref n.visCstType); // 1 - static

                    if (Version >= 3)
                    {
                        if (rw.Boolean(n.preLightGenerator is not null))
                        {
                            // SPlugSolidPreLightGen::Archive
                            rw.ReadableWritable<PreLightGen>(ref n.preLightGenerator);
                        }

                        if (Version >= 4)
                        {
                            rw.FileTime(ref n.fileWriteTime);

                            if (Version >= 5)
                            {
                                rw.String(ref U03); // something geom inst

                                if (Version >= 7)
                                {
                                    rw.String(ref n.materialsFolderName); // referring to GetMaterialsFolderNameFromFolder

                                    if (Version >= 19)
                                    {
                                        rw.String(ref U04); // some shader?
                                    }

                                    if (Version >= 8)
                                    {
                                        rw.ArrayReadableWritable<Light>(ref n.lights!);

                                        if (Version < 16)
                                        {
                                            rw.ListNodeRef<CPlugMaterialUserInst>(ref n.materialInsts!);
                                        }

                                        if (Version >= 10)
                                        {
                                            rw.ListNodeRef<CPlugLightUserModel>(ref n.lightUserModels!);
                                            rw.ArrayReadableWritable<LightInst>(ref n.lightInsts!);

                                            if (Version >= 11)
                                            {
                                                rw.Int32(ref n.damageZone);

                                                if (Version >= 12)
                                                {
                                                    rw.UInt32(ref n.flags); // DoData

                                                    if (Version < 28)
                                                    {
                                                        // Flags are adjusted
                                                    }

                                                    if (Version >= 13)
                                                    {
                                                        rw.Int32(ref U05); // fake occ something? very much often constant 1

                                                        if (Version >= 14)
                                                        {
                                                            rw.String(ref U06!);

                                                            if (Version >= 15)
                                                            {
                                                                if (Version < 29)
                                                                {
                                                                    materialCount = rw.Int32(n.customMaterials?.Length ?? 0);
                                                                }

                                                                if (Version >= 30)
                                                                {
                                                                    rw.Int32(ref U07);
                                                                }

                                                                rw.ArrayReadableWritable<Material>(ref n.customMaterials!, materialCount, Version);

                                                                if (Version >= 17)
                                                                {
                                                                    if (Version < 21)
                                                                    {
                                                                        rw.Array<BoxAligned>(ref n.boxes);
                                                                    }

                                                                    if (Version >= 20)
                                                                    {
                                                                        rw.ArrayId(ref n.joints);

                                                                        // END OF MP4

                                                                        if (Version >= 22)
                                                                        {
                                                                            rw.Array<int>(ref U10);

                                                                            if (Version >= 23)
                                                                            {
                                                                                if (Version >= 38)
                                                                                {
                                                                                    rw.ArrayId(ref U20);
                                                                                }
                                                                                else
                                                                                {
                                                                                    rw.Array<int>(ref U11);
                                                                                }

                                                                                rw.Array<int>(ref U12);

                                                                                if (Version >= 24)
                                                                                {
                                                                                    rw.Int32(ref U13);

                                                                                    if (Version >= 25)
                                                                                    {
                                                                                        rw.NodeRef(ref U14Ref);
                                                                                        rw.Single(ref U15);
                                                                                        rw.Single(ref U16);

                                                                                        if (Version >= 27)
                                                                                        {
                                                                                            rw.Id(ref U17);

                                                                                            if (Version >= 31)
                                                                                            {
                                                                                                rw.Int32(ref U18); // array of 2 int-sized values

                                                                                                if (U18 > 0)
                                                                                                {
                                                                                                    throw new NotSupportedException("U18 > 0 is not supported.");
                                                                                                }

                                                                                                if (Version >= 33)
                                                                                                {
                                                                                                    if (Version < 34)
                                                                                                    {
                                                                                                        rw.Int32(0);
                                                                                                    }

                                                                                                    // ValueTuple<int, int, int, int, int> has padding; the wire record is five Int32s.
                                                                                                    var count = rw.Int32(U19?.Length ?? 0);
                                                                                                    if (rw.Reader is not null)
                                                                                                    {
                                                                                                        U19 = new (int, int, int, int, int)[count];
                                                                                                    }
                                                                                                    for (var i = 0; i < count; i++)
                                                                                                    {
                                                                                                        rw.Int32(ref U19![i].Item1);
                                                                                                        rw.Int32(ref U19[i].Item2);
                                                                                                        rw.Int32(ref U19[i].Item3);
                                                                                                        rw.Int32(ref U19[i].Item4);
                                                                                                        rw.Int32(ref U19[i].Item5);
                                                                                                    }

                                                                                                    if (Version >= 35)
                                                                                                    {
                                                                                                        rw.NodeRef(ref U21Ref);

                                                                                                        if (Version < 36)
                                                                                                        {
                                                                                                            rw.Int32(ref U22);
                                                                                                        }
                                                                                                        else
                                                                                                        {
                                                                                                            rw.ListNodeRef<CPlugVisual>(ref U23!);
                                                                                                            rw.ListNodeRef<CPlugMaterial>(ref U24!);

                                                                                                            if (Version >= 37)
                                                                                                            {
                                                                                                                rw.Int32(ref U25); // array

                                                                                                                if (U25 > 0)
                                                                                                                {
                                                                                                                    throw new NotSupportedException("U25 > 0 is not supported.");
                                                                                                                }
                                                                                                            }
                                                                                                        }

                                                                                                        if (Version >= 39)
                                                                                                        {
                                                                                                            rw.NodeRef(ref U26Ref);

                                                                                                            if (Version >= 40)
                                                                                                            {
                                                                                                                rw.Int32(ref U27);

                                                                                                                if (U27 > 0)
                                                                                                                {
                                                                                                                    throw new NotSupportedException("U27 > 0 is not supported.");
                                                                                                                }
                                                                                                            }
                                                                                                        }
                                                                                                    }
                                                                                                }
                                                                                            }
                                                                                        }
                                                                                    }
                                                                                }
                                                                            }
                                                                        }
                                                                    }
                                                                }
                                                            }
                                                        }
                                                    }
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }
    }
}
