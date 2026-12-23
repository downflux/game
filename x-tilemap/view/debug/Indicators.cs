using System.Collections.Generic;
using Godot;

namespace DF.X.TileMap.View.DebugMap;

public partial class Indicators : TileMapLayer
{
	public void Render(Model.Map m)
	{
		this.Clear();
		List<List<Vector2I>> cs = m.Contours().Get();
		for (int i = 0; i < cs.Count; i++)
		{
			foreach (Vector2I c in cs[i])
			{
				this.SetCell(c, 0, new Vector2I(i, 0));
			}
		}
	}
}