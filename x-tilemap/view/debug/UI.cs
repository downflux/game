using System;
using System.ComponentModel;
using System.Threading;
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
				Seed = (ulong)this.GetNode<Godot.SpinBox>("Seed/Value").Value,
				TerrainElevationBias = (float)this.GetNode<Godot.HSlider>("ElevationBias/Value").Value,
				TerrainOceanBias = (float)this.GetNode<Godot.HSlider>("OceanBias/Value").Value,
				TerrainRampDeformation = (float)this.GetNode<Godot.HSlider>("RampDeformation/Value").Value,
				Features = Lib.Generator.Features.FEATURE_NONE | (
					this.GetNode<Godot.CheckButton>("SmoothTerrace/Value").ButtonPressed ? Lib.Generator.Features.FEATURE_TERRACE_SMOOTHING : Lib.Generator.Features.FEATURE_NONE) | (
					this.GetNode<Godot.CheckButton>("TerraceOffset/Value").ButtonPressed ? Lib.Generator.Features.FEATURE_TERRACE_OFFSET : Lib.Generator.Features.FEATURE_NONE) | (
					this.GetNode<Godot.CheckButton>("GenerateOcean/Value").ButtonPressed ? Lib.Generator.Features.FEATURE_TERRACE_OCEAN : Lib.Generator.Features.FEATURE_NONE) | (
					this.GetNode<Godot.CheckButton>("GenerateRamp/Value").ButtonPressed ? Lib.Generator.Features.FEATURE_GENERATE_RAMP : Lib.Generator.Features.FEATURE_NONE) | (
					this.GetNode<Godot.CheckButton>("XDebug/Value").ButtonPressed ? Lib.Generator.Features.FEATURE_X_DEBUG : Lib.Generator.Features.FEATURE_NONE),

			};
		}
		set
		{
			if (!IsNodeReady())
			{
				return;
			}
			this.GetNode<Godot.SpinBox>("Seed/Value").Value = value.Seed;
			this.GetNode<Godot.HSlider>("ElevationBias/Value").Value = value.TerrainElevationBias;
			this.GetNode<Godot.HSlider>("OceanBias/Value").Value = value.TerrainOceanBias;
			this.GetNode<Godot.HSlider>("RampDeformation/Value").Value = value.TerrainRampDeformation;
			this.GetNode<Godot.CheckButton>("SmoothTerrace/Value").ButtonPressed = value.Features.HasFlag(Lib.Generator.Features.FEATURE_TERRACE_SMOOTHING);
			this.GetNode<Godot.CheckButton>("TerraceOffset/Value").ButtonPressed = value.Features.HasFlag(Lib.Generator.Features.FEATURE_TERRACE_OFFSET);
			this.GetNode<Godot.CheckButton>("GenerateOcean/Value").ButtonPressed = value.Features.HasFlag(Lib.Generator.Features.FEATURE_TERRACE_OCEAN);
			this.GetNode<Godot.CheckButton>("GenerateRamp/Value").ButtonPressed = value.Features.HasFlag(Lib.Generator.Features.FEATURE_GENERATE_RAMP);
			this.GetNode<Godot.CheckButton>("XDebug/Value").ButtonPressed = value.Features.HasFlag(Lib.Generator.Features.FEATURE_X_DEBUG);
		}
	}

	public event EventHandler<Lib.Generator.Config>? IsChangedEventHandler;

	public override void _Ready()
	{
		this.GetNode<Godot.SpinBox>("Seed/Value").ValueChanged += _v => this.IsChangedEventHandler?.Invoke(this, this.Config);
		this.GetNode<Godot.HSlider>("ElevationBias/Value").ValueChanged += _v => this.IsChangedEventHandler?.Invoke(this, this.Config);
		this.GetNode<Godot.HSlider>("OceanBias/Value").ValueChanged += _v => this.IsChangedEventHandler?.Invoke(this, this.Config);
		this.GetNode<Godot.HSlider>("RampDeformation/Value").ValueChanged += _v => this.IsChangedEventHandler?.Invoke(this, this.Config);
		this.GetNode<Godot.CheckButton>("SmoothTerrace/Value").Toggled += _v => this.IsChangedEventHandler?.Invoke(this, this.Config);
		this.GetNode<Godot.CheckButton>("TerraceOffset/Value").Toggled += _v => this.IsChangedEventHandler?.Invoke(this, this.Config);
		this.GetNode<Godot.CheckButton>("GenerateOcean/Value").Toggled += _v => this.IsChangedEventHandler?.Invoke(this, this.Config);
		this.GetNode<Godot.CheckButton>("GenerateRamp/Value").Toggled += _v => this.IsChangedEventHandler?.Invoke(this, this.Config);
		this.GetNode<Godot.CheckButton>("XDebug/Value").Toggled += _v => this.IsChangedEventHandler?.Invoke(this, this.Config);
	}
}
