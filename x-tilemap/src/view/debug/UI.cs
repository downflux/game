using System;
using Godot;

namespace DF.X.TileMap.View.DebugMap;

public partial class UI : Node2D
{
	public Controller.Generator.Config Config
	{
		get
		{
			if (!IsNodeReady())
			{
				return new Controller.Generator.Config { };
			}
			return new Controller.Generator.Config
			{
				Seed = (ulong)this.GetNode<Godot.SpinBox>("Terrain/Seed/Value").Value,
				TerrainElevationBias = (float)this.GetNode<Godot.HSlider>("Terrain/ElevationBias/Value").Value,
				TerrainOceanBias = (float)this.GetNode<Godot.HSlider>("Terrain/OceanBias/Value").Value,
				TerrainRampDeformation = (float)this.GetNode<Godot.HSlider>("Structures/RampDeformation/Value").Value,
				TerrainTerraceSize = (float)this.GetNode<Godot.HSlider>("Terrain/TerraceSize/Value").Value,
				TerrainOceanDepthBias = (float)this.GetNode<Godot.HSlider>("Terrain/OceanDepth/Value").Value,
				Features = Controller.Generator.Features.FEATURE_NONE | (
					this.GetNode<Godot.CheckButton>("Terrain/SmoothTerrace/Value").ButtonPressed ? Controller.Generator.Features.FEATURE_TERRACE_SMOOTHING : Controller.Generator.Features.FEATURE_NONE) | (
					this.GetNode<Godot.CheckButton>("Terrain/GenerateOffset/Value").ButtonPressed ? Controller.Generator.Features.FEATURE_TERRACE_OFFSET : Controller.Generator.Features.FEATURE_NONE) | (
					this.GetNode<Godot.CheckButton>("Terrain/SmoothOffset/Value").ButtonPressed ? Controller.Generator.Features.FEATURE_TERRACE_SMOOTH_OFFSET : Controller.Generator.Features.FEATURE_NONE) | (
					this.GetNode<Godot.CheckButton>("Terrain/GenerateOcean/Value").ButtonPressed ? Controller.Generator.Features.FEATURE_TERRACE_OCEAN : Controller.Generator.Features.FEATURE_NONE) | (
					this.GetNode<Godot.CheckButton>("Structures/GenerateRamp/Value").ButtonPressed ? Controller.Generator.Features.FEATURE_GENERATE_RAMP : Controller.Generator.Features.FEATURE_NONE) | (
					this.GetNode<Godot.CheckButton>("XDebug/Value").ButtonPressed ? Controller.Generator.Features.FEATURE_X_DEBUG : Controller.Generator.Features.FEATURE_NONE),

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
			this.GetNode<Godot.HSlider>("Terrain/OceanDepth/Value").Value = value.TerrainOceanDepthBias;
			this.GetNode<Godot.CheckButton>("Terrain/SmoothTerrace/Value").ButtonPressed = value.Features.HasFlag(Controller.Generator.Features.FEATURE_TERRACE_SMOOTHING);
			this.GetNode<Godot.CheckButton>("Terrain/GenerateOffset/Value").ButtonPressed = value.Features.HasFlag(Controller.Generator.Features.FEATURE_TERRACE_OFFSET);
			this.GetNode<Godot.CheckButton>("Terrain/SmoothOffset/Value").ButtonPressed = value.Features.HasFlag(Controller.Generator.Features.FEATURE_TERRACE_SMOOTH_OFFSET);
			this.GetNode<Godot.CheckButton>("Terrain/GenerateOcean/Value").ButtonPressed = value.Features.HasFlag(Controller.Generator.Features.FEATURE_TERRACE_OCEAN);
			this.GetNode<Godot.CheckButton>("Structures/GenerateRamp/Value").ButtonPressed = value.Features.HasFlag(Controller.Generator.Features.FEATURE_GENERATE_RAMP);
			this.GetNode<Godot.CheckButton>("XDebug/Value").ButtonPressed = value.Features.HasFlag(Controller.Generator.Features.FEATURE_X_DEBUG);
		}
	}

	public event EventHandler<Controller.Generator.Config>? IsChangedEventHandler;

	public override void _Ready()
	{
		this.GetNode<Godot.SpinBox>("Terrain/Seed/Value").ValueChanged += _v => this.IsChangedEventHandler?.Invoke(this, this.Config);
		this.GetNode<Godot.HSlider>("Terrain/ElevationBias/Value").ValueChanged += _v => this.IsChangedEventHandler?.Invoke(this, this.Config);
		this.GetNode<Godot.HSlider>("Terrain/OceanBias/Value").ValueChanged += _v => this.IsChangedEventHandler?.Invoke(this, this.Config);
		this.GetNode<Godot.HSlider>("Structures/RampDeformation/Value").ValueChanged += _v => this.IsChangedEventHandler?.Invoke(this, this.Config);
		this.GetNode<Godot.HSlider>("Terrain/TerraceSize/Value").ValueChanged += _v => this.IsChangedEventHandler?.Invoke(this, this.Config);
		this.GetNode<Godot.HSlider>("Terrain/OceanDepth/Value").ValueChanged += _v => this.IsChangedEventHandler?.Invoke(this, this.Config);
		this.GetNode<Godot.CheckButton>("Terrain/SmoothTerrace/Value").Toggled += _v => this.IsChangedEventHandler?.Invoke(this, this.Config);
		this.GetNode<Godot.CheckButton>("Terrain/GenerateOffset/Value").Toggled += _v => this.IsChangedEventHandler?.Invoke(this, this.Config);
		this.GetNode<Godot.CheckButton>("Terrain/SmoothOffset/Value").Toggled += _v => this.IsChangedEventHandler?.Invoke(this, this.Config);
		this.GetNode<Godot.CheckButton>("Terrain/GenerateOcean/Value").Toggled += _v => this.IsChangedEventHandler?.Invoke(this, this.Config);
		this.GetNode<Godot.CheckButton>("Structures/GenerateRamp/Value").Toggled += _v => this.IsChangedEventHandler?.Invoke(this, this.Config);
		this.GetNode<Godot.CheckButton>("XDebug/Value").Toggled += _v => this.IsChangedEventHandler?.Invoke(this, this.Config);
	}
}
