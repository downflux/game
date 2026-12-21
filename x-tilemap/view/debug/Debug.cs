using System;
using Godot;

namespace DF.X.TileMap.View.DebugMap;

public partial class Debug : Node2D
{
	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
		// TODO(minkezhang): Hook up to signal instead.
		this.GetNode<Label>("Seed").Text = String.Format("Seed: {0}", GetNode<View.DebugMap.Map>("Map").Seed);
		this.GetNode<View.DebugMap.UI>("UI").IsChangedEventHandler += (sender, c) => Refresh(0);
	}

	public void Refresh(ulong seed)
	{
		this.GetNode<Label>("Seed").Text = String.Format("Seed: {0}", seed);
		this.GetNode<View.DebugMap.Map>("Map").Generate(seed);
	}

	public override void _UnhandledInput(InputEvent e)
	{
		if (e is InputEventMouseButton em)
		{
			if (em.Pressed && em.ButtonIndex == MouseButton.Left)
			{
				this.Refresh(GD.Randi());
			}
		}
	}
}
