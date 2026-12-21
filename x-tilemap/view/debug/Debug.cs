using System;
using DF.X.TileMap.Lib.Generator;
using Godot;

namespace DF.X.TileMap.View.DebugMap;

public partial class Debug : Node2D
{
	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
		Lib.Generator.Config c = new Lib.Generator.Config { };
		this.GetNode<View.DebugMap.UI>("UI").Config = c;
		this.Refresh(c);
		this.GetNode<View.DebugMap.UI>("UI").IsChangedEventHandler += (sender, c) => Refresh(c);

	}

	public void Refresh(Config c)
	{
		this.GetNode<View.DebugMap.Map>("Map").Generate(c);
	}

	public override void _UnhandledInput(InputEvent e)
	{
		if (e is InputEventMouseButton em)
		{
			if (em.Pressed && em.ButtonIndex == MouseButton.Left)
			{
				Lib.Generator.Config c = this.GetNode<View.DebugMap.UI>("UI").Config with { Seed = GD.Randi() };
				this.GetNode<View.DebugMap.UI>("UI").Config = c;
				this.Refresh(c);
			}
		}
	}
}
