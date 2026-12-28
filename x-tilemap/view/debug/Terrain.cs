using Godot;

namespace DF.X.TileMap.View.DebugMap;

public partial class Terrain : TileMapLayer
{
	public void Render(Model.Map m)
	{
		this.Clear();

		foreach (Model.TerrainInfo ti in Model.Terrain.ForEach(m.Terrain()))
		{
			Vector2I atlas = new(-1, (int)ti.Terrace!.Value);
			if (ti.CliffDistance == 0)
			{
				atlas = new(5, atlas.Y);
			}
			else if (ti.Offset == null)
			{
				atlas = new(6, atlas.Y);
			}
			else
			{
				atlas = new(ti.Offset.Value + 2, atlas.Y);
			}
			this.SetCell(ti.Position, 0, atlas);
		}
	}
}