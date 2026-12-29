using System.Collections.Generic;
using Godot;
using System.Linq;

namespace DF.X.TileMap.View.DebugMap;

public partial class Contours : TileMapLayer
{
	public void Render(Model.Map m)
	{
		this.Clear();

		int i = 0;
		int n = 0;

		foreach (Model.ContourInfo c in Model.Contours.ForEach(m.Terrain().Contours()))
		{
			n += 1;
			for (int j = 0; j < c.Segment.Count; j++)
			{
				Vector2I p = c.Segment[j];
				Vector2I atlas = new Vector2I(i, 0);
				if (j == 0)
				{
					atlas = new Vector2I(0, 1);
				}
				else if (j == c.Segment.Count - 1)
				{
					atlas = new Vector2I(1, 1);
				}
				this.SetCell(p, 0, atlas);
			}

			i = (i + 1) % 4;
		}
	}
}