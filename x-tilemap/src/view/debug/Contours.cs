using System.Collections.Generic;
using Godot;
using System.Linq;

namespace DF.X.TileMap.View.DebugMap;

public partial class Contours : TileMapLayer
{
	public void Render(Model.Map m)
	{
		this.Clear();

		foreach (Model.ContourInfo c in Model.Contours.ForEach(m.Terrain().Contours()))
		{
			for (int j = 0; j < c.Segment.Count; j++)
			{
				Vector2I p = c.Segment[j];
				Vector2I atlas = new Vector2I(0, 0);
				if (j == 0)
				{
					atlas = new Vector2I(1, 0);
				}
				else if (j == c.Segment.Count - 1)
				{
					atlas = new Vector2I(2, 0);
				}
				this.SetCell(p, 0, atlas);
			}
		}
	}
}