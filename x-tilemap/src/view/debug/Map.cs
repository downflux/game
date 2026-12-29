using Godot;
using System;

namespace DF.X.TileMap.View.DebugMap;

public partial class Map : Node2D
{
	[Export]
	public Vector2I Dimension;

	private Model.Map? map;
	private Controller.Generator.Terrain terrain_generator = new();

	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
		this.map = new(this.Dimension);
	}

	public void Generate(Controller.Generator.Config c)
	{
		this.map!.Clear();
		this.terrain_generator.Generate(this.map, c);

		this.GetNode<View.DebugMap.Terrain>("Terrain").Render(this.map);
		this.GetNode<View.DebugMap.Contours>("Contours").Render(this.map);
	}
}
