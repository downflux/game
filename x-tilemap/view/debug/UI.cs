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
				Seed = (ulong)this.GetNode<Godot.SpinBox>("Terrain/Seed/Value").Value,
				TerrainElevationBias = (float)this.GetNode<Godot.HSlider>("Terrain/ElevationBias/Value").Value,
				TerrainOceanBias = (float)this.GetNode<Godot.HSlider>("Terrain/OceanBias/Value").Value,
				TerrainRampDeformation = (float)this.GetNode<Godot.HSlider>("Structures/RampDeformation/Value").Value,
				TerrainTerraceSize = (float)this.GetNode<Godot.HSlider>("Terrain/TerraceSize/Value").Value,
				Features = Lib.Generator.Features.FEATURE_NONE | (
					this.GetNode<Godot.CheckButton>("Terrain/SmoothTerrace/Value").ButtonPressed ? Lib.Generator.Features.FEATURE_TERRACE_SMOOTHING : Lib.Generator.Features.FEATURE_NONE) | (
					this.GetNode<Godot.CheckButton>("Terrain/TerraceOffset/Value").ButtonPressed ? Lib.Generator.Features.FEATURE_TERRACE_OFFSET : Lib.Generator.Features.FEATURE_NONE) | (
					this.GetNode<Godot.CheckButton>("Terrain/GenerateOcean/Value").ButtonPressed ? Lib.Generator.Features.FEATURE_TERRACE_OCEAN : Lib.Generator.Features.FEATURE_NONE) | (
					this.GetNode<Godot.CheckButton>("Structures/GenerateRamp/Value").ButtonPressed ? Lib.Generator.Features.FEATURE_GENERATE_RAMP : Lib.Generator.Features.FEATURE_NONE) | (
					this.GetNode<Godot.CheckButton>("XDebug/Value").ButtonPressed ? Lib.Generator.Features.FEATURE_X_DEBUG : Lib.Generator.Features.FEATURE_NONE),

			};
		}
		set
		{
			if (!IsNodeReady())
			{
				return;
			}
			this.GetNode<Godot.SpinBox>("Terrain/Seed/Value").Value = value.Seed;
			this.GetNode<Godot.HSlider>("Terrain/ElevationBias/Value").Value = value.TerrainElevationBias;
			this.GetNode<Godot.HSlider>("Terrain/OceanBias/Value").Value = value.TerrainOceanBias;
			this.GetNode<Godot.HSlider>("Structures/RampDeformation/Value").Value = value.TerrainRampDeformation;
			this.GetNode<Godot.HSlider>("Terrain/TerraceSize/Value").Value = value.TerrainTerraceSize;
			this.GetNode<Godot.CheckButton>("Terrain/SmoothTerrace/Value").ButtonPressed = value.Features.HasFlag(Lib.Generator.Features.FEATURE_TERRACE_SMOOTHING);
			this.GetNode<Godot.CheckButton>("Terrain/TerraceOffset/Value").ButtonPressed = value.Features.HasFlag(Lib.Generator.Features.FEATURE_TERRACE_OFFSET);
			this.GetNode<Godot.CheckButton>("Terrain/GenerateOcean/Value").ButtonPressed = value.Features.HasFlag(Lib.Generator.Features.FEATURE_TERRACE_OCEAN);
			this.GetNode<Godot.CheckButton>("Structures/GenerateRamp/Value").ButtonPressed = value.Features.HasFlag(Lib.Generator.Features.FEATURE_GENERATE_RAMP);
			this.GetNode<Godot.CheckButton>("XDebug/Value").ButtonPressed = value.Features.HasFlag(Lib.Generator.Features.FEATURE_X_DEBUG);
		}
	}

	public event EventHandler<Lib.Generator.Config>? IsChangedEventHandler;

	public override void _Ready()
	{
		this.GetNode<Godot.SpinBox>("Terrain/Seed/Value").ValueChanged += _v => this.IsChangedEventHandler?.Invoke(this, this.Config);
		this.GetNode<Godot.HSlider>("Terrain/ElevationBias/Value").ValueChanged += _v => this.IsChangedEventHandler?.Invoke(this, this.Config);
		this.GetNode<Godot.HSlider>("Terrain/OceanBias/Value").ValueChanged += _v => this.IsChangedEventHandler?.Invoke(this, this.Config);
		this.GetNode<Godot.HSlider>("Structures/RampDeformation/Value").ValueChanged += _v => this.IsChangedEventHandler?.Invoke(this, this.Config);
		this.GetNode<Godot.HSlider>("Terrain/TerraceSize/Value").ValueChanged += _v => this.IsChangedEventHandler?.Invoke(this, this.Config);
		this.GetNode<Godot.CheckButton>("Terrain/SmoothTerrace/Value").Toggled += _v => this.IsChangedEventHandler?.Invoke(this, this.Config);
		this.GetNode<Godot.CheckButton>("Terrain/TerraceOffset/Value").Toggled += _v => this.IsChangedEventHandler?.Invoke(this, this.Config);
		this.GetNode<Godot.CheckButton>("Terrain/GenerateOcean/Value").Toggled += _v => this.IsChangedEventHandler?.Invoke(this, this.Config);
		this.GetNode<Godot.CheckButton>("Structures/GenerateRamp/Value").Toggled += _v => this.IsChangedEventHandler?.Invoke(this, this.Config);
		this.GetNode<Godot.CheckButton>("XDebug/Value").Toggled += _v => this.IsChangedEventHandler?.Invoke(this, this.Config);
	}
}
