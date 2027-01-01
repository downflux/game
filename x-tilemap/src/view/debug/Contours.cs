using System.Collections.Generic;
using Godot;
using System.Linq;

namespace DF.X.TileMap.View.DebugMap;

public partial class Contours : TileMapLayer
{
	public void Render(Model.Map m)
	{
		this.Clear();

		foreach (Model.TerrainInfo ti in Model.Terrain.ForEach(m.Terrain()).Where(x => x.Ramp.Face != Lib.Ramp.Face.FACE_NONE))
		{
			Vector2I atlas = new Vector2I(0, 0);
			if (ti.Ramp.Component == Lib.Ramp.RampComponent.COMPONENT_HEAD)
			{
				atlas = new Vector2I(1, 0);
			}
			if (ti.Ramp.Component == Lib.Ramp.RampComponent.COMPONENT_TAIL)
			{
				atlas = new Vector2I(2, 0);
			}
			this.SetCell(ti.Position, 0, atlas);
		}
	}
}