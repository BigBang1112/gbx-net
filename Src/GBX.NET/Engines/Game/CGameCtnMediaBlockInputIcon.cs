namespace GBX.NET.Engines.Game;

public partial class CGameCtnMediaBlockInputIcon : CGameCtnMediaBlock.IHasKeys
{
    IEnumerable<IKey> IHasKeys.Keys => Effect?.Keys ?? [];
}
