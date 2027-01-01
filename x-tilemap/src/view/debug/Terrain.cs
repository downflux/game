using Godot;

namespace DF.X.TileMap.View.DebugMap;

public partial class Terrain : TileMapLayer
{
	public void Render(Model.Map m)
	{
		this.Clear();

		foreach (Model.TerrainInfo ti in Model.Terrain.ForEach(m.Terrain()))
		{
			Vector2I atlas = new(-1, (int)ti.Terrace);
			if (ti.Flags.HasFlag(Model.TerrainInfo.Flag.FLAG_IS_CLIFF_EDGE))
			{
				atlas = new(5, atlas.Y);
			}
			else
			{
				atlas = new(ti.Offset + 2, atlas.Y);
			}
			this.SetCell(ti.Position, 0, atlas);
		}
	}
}