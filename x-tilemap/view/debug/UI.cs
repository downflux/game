using System;
using System.ComponentModel;
using Godot;

namespace DF.X.TileMap.View.DebugMap;

public partial class UI : Node2D
{
	public Lib.Generator.Config Config
	{
		get
		{
			if (!IsNodeReady())
			{
				return new Lib.Generator.Config { };
			}
			return new Lib.Generator.Config
			{
				TerrainLowElevationWeighting = (float)this.GetNode<Godot.SpinBox>("LowElevation/Value").Value,
				TerrainHighElevationCutoff = (float)this.GetNode<Godot.SpinBox>("HighElevation/Value").Value,
				Features = Lib.Generator.Features.FEATURE_NONE | (
					this.GetNode<Godot.CheckButton>("SmoothTerrace/Value").ButtonPressed ? Lib.Generator.Features.FEATURE_TERRACE_SMOOTHING : Lib.Generator.Features.FEATURE_NONE),
			};
		}
	}

	public event EventHandler<Lib.Generator.Config> IsChangedEventHandler;

	public override void _Ready()
	{
		this.GetNode<Godot.SpinBox>("LowElevation/Value").ValueChanged += _v => this.IsChangedEventHandler?.Invoke(this, this.Config);
		this.GetNode<Godot.SpinBox>("HighElevation/Value").ValueChanged += _v => this.IsChangedEventHandler?.Invoke(this, this.Config);
		this.GetNode<Godot.CheckButton>("SmoothTerrace/Value").Toggled += _v => this.IsChangedEventHandler?.Invoke(this, this.Config);
	}
}
