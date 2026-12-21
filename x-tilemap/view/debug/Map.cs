using System;
using Godot;

namespace DF.X.TileMap.View.DebugMap;

public partial class Map : TileMapLayer
{
	[Export]
	public Vector2I Dimension;

	private Model.Map map;
	private Lib.Generator.Terrain terrain_generator = new();
	private Lib.Generator.Config config;

	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
		this.map = new(this.Dimension);
	}

	public void Generate(Lib.Generator.Config c)
	{
		this.map.Clear();
		this.terrain_generator.Generate(this.map, c);
		foreach (Model.TerrainInfo ti in Model.Terrain.ForEach(this.map.Terrain()))
		{
			Vector2I atlas = new(-1, ti.Terrace.Value);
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
