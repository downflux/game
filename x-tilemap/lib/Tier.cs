namespace DF.X.TileMap.Lib;

/// <summary>
/// A map "tier" is a logical z-layer consisting of a set of tiles at a specific
/// height h.
/// 
/// We call this a tier in opposition to other words like "layer", as e.g.
/// Godot TileMapLayer and a specific z-index may both be referred to by the
/// same name.
/// 
/// A map tier value is strictly between the closed interval [0, 31]. The sea
/// level however, may vary from map to map; anything below the sea-level will
/// be filled with water tiles.
/// </summary>
public static class K
{
	public const uint TIER_MIN = 0;
	public const uint TIER_MAX = 31;
	public const uint TIER_NULL = 32;

	public const int Z_INDICES_PER_TIER = 3;
}

public enum ZIndexOffset
{
	Ground = 0,
	CliffTop = 0,

	CliffBottom = -K.Z_INDICES_PER_TIER,
	Decoration = 1,

	Structure = 2,
	Entity = 2,
}
