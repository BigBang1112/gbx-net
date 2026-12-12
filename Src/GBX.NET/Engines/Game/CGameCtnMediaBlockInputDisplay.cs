namespace GBX.NET.Engines.Game;

public partial class CGameCtnMediaBlockInputDisplay : CGameCtnMediaBlock.IHasKeys
{
    IEnumerable<IKey> IHasKeys.Keys => Effect?.Keys ?? [];
}
