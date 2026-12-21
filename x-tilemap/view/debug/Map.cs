using System;
using Godot;

namespace DF.X.TileMap.View.DebugMap;

public partial class Map : TileMapLayer
{
	[ExportGroup("Features", "Feature")]
	[Export]
	public bool FeatureTerrainSmoothing = new Lib.Generator.Config().Features.HasFlag(Lib.Generator.Features.FEATURE_TERRACE_SMOOTHING);

	[ExportGroup("Weights", "Weight")]
	[Export]
	public float WeightTerrainLowElevation = new Lib.Generator.Config().TerrainLowElevationWeighting;

	[Export]
	public float WeightTerrainHighElevationCutoff = new Lib.Generator.Config().TerrainHighElevationCutoff;

	[Export]
	public ulong Seed;

	[Export]
	public Vector2I Dimension;

	private Model.Map map;
	private Lib.Generator.Terrain terrain_generator;
	private Lib.Generator.Config config;

	private void SetConfig()
	{
		Lib.Generator.Config c = new Lib.Generator.Config
		{
			TerrainLowElevationWeighting = 1.6f,  // this.WeightTerrainLowElevation,
			TerrainHighElevationCutoff = 0.85f,  // this.WeightTerrainHighElevationCutoff,
			Features = Lib.Generator.Features.FEATURE_NONE | (
				this.FeatureTerrainSmoothing ? Lib.Generator.Features.FEATURE_TERRACE_SMOOTHING : Lib.Generator.Features.FEATURE_NONE),
		};
		this.config = c;
	}

	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
		this.SetConfig();
		this.map = new(this.Dimension);
		this.terrain_generator = new(this.Seed, this.config);
		this.Generate(this.Seed);
	}

	public void Generate(ulong seed)
	{
		this.map.Clear();
		this.terrain_generator.Generate(this.map, seed);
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
