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

			foreach (Vector2I p in c.Segment)
			{
				this.SetCell(p, 0, new(i, 0));
			}

			i = (i + 1) % 2;
		}

		GD.Print("n_contours = {0}", n);
	}
}