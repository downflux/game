using System;
using Godot;

namespace DF.X.TileMap.View.DebugMap;

public partial class Map : TileMapLayer
{
	[Export]
	public ulong Seed;

	[Export]
	public Vector2I Dimension;

	private Model.Map map;
	private Lib.Generator.Terrain terrain_generator;

	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
		this.map = new(this.Dimension);
		this.terrain_generator = new(this.Seed, new Lib.Generator.Config { });
		this.Generate(this.Seed);
	}

	public void Generate(ulong seed)
	{
		this.map.Clear();
		this.terrain_generator.Generate(this.map, seed);
		foreach (Model.TerrainInfo ti in Model.Terrain.ForEach(this.map.Terrain()))
		{
			Vector2I atlas = new(-1, ti.Terrace);
			if (ti.CliffDistance == 0)
			{
				atlas = new(5, atlas.Y);
			}
			else if (ti.Height < 0)
			{
				atlas = new(6, atlas.Y);
			}
			else
			{
				atlas = new(
					ti.Height - (ti.Terrace * 5) + 2,
					atlas.Y);
			}
			this.SetCell(ti.Position, 0, atlas);
		}
	}
}
