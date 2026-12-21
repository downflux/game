using System.Collections.Generic;
using System.Linq;
using DF.X.TileMap.Lib.Generator;
using Godot;

namespace DF.X.TileMap.View.DebugMap;

public partial class Debug : Node2D
{
	private Stack<ulong> seed_history = new();

	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
		Lib.Generator.Config c = new Lib.Generator.Config { };
		this.seed_history.Push(c.Seed);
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
			if (em.Pressed)
			{
				if (em.ButtonIndex == MouseButton.Left)
				{
					ulong seed = GD.Randi();
					this.seed_history.Push(seed);
					Lib.Generator.Config c = this.GetNode<View.DebugMap.UI>("UI").Config with { Seed = seed };
					this.GetNode<View.DebugMap.UI>("UI").Config = c;
					this.Refresh(c);
				}
				// Right click will load in the previous seed.
				else if (em.ButtonIndex == MouseButton.Right && this.seed_history.Count() > 1)
				{
					this.seed_history.Pop();
					ulong seed = this.seed_history.Peek();
					Lib.Generator.Config c = this.GetNode<View.DebugMap.UI>("UI").Config with { Seed = seed };
					this.GetNode<View.DebugMap.UI>("UI").Config = c;
					this.Refresh(c);
				}
			}
		}
	}
}
