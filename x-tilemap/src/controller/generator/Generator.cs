using System;
using System.Collections.Generic;
using System.Linq;
using DF.X.TileMap.Lib.Algorithms;
using DF.X.TileMap.Model;
using Godot;

namespace DF.X.TileMap.Controller.Generator;

[Flags]
public enum Features
{
	FEATURE_NONE = 0,
	FEATURE_TERRACE_SMOOTHING = 1 << 1,
	FEATURE_TERRACE_OFFSET = 1 << 2,
	FEATURE_TERRACE_SMOOTH_OFFSET = 1 << 3,
	FEATURE_TERRACE_OCEAN = 1 << 4,
	FEATURE_GENERATE_RAMP = 1 << 5,
	FEATURE_X_DEBUG = 1 << 6,
}

/// <summary>
/// TODO(minkezhang): Normalize all weights / cutoffs to [0, 1].
/// 
/// Properties marked readonly are due to rendering limitations. The included
/// spritesheet  
/// </summary>
public struct Config
{
	/// <summary>
	/// KTerrainMaxTerraceVariation represents the maximum relative elevation
	/// change with respect to a terrace. Setting to <c>2</c> means the height
	/// delta is in the closed interval <c>[-2, 2]</c>.
	/// </summary>
	public readonly int KTerrainMaxTerraceVariation = 2;
	public readonly int KTerrainTerraceElevation = 5;

	public ulong Seed = 0;

	/// <summary>
	/// TerrainElevationBias represents the preference for low or high terraces
	/// during terrace generation. This is a normalized value in the closed
	/// interval <c>[0, 1]</c>. A lower value will generate lower terraces more
	/// frequently.
	/// </summary>
	public float TerrainElevationBias = 0.5f;

	/// <summary>
	/// TerrainTerraceSize represents the relative size of the peaks generated
	/// by the terrace noise function. This is a normalized value in the closed
	/// interval <c>[0, 1]</c>. A lower level will generate smaller terraces.
	/// </summary>
	public float TerrainTerraceSize = 0.5f;

	/// <summary>
	/// TerrainOceanBias represents the preference for more or less oceans during
	/// terrace generation. This is on top of the bodies of water generated
	/// normally. Oceans may be adjacent to GROUND and PLATEAU. This is a
	/// normalized value in the closed interval <c>[0, 1]</c>. A lower
	/// value will generate less oceans.
	/// </summary>
	public float TerrainOceanBias = 0.5f;

	/// <summary>
	/// TerrainRampDeformation represents how sensitive the contour line detection
	/// algorithm is for finding ramp site candidates. This is a normalized value
	/// in the closed interval <c>[0, 1]</c>. The higher the value, the more
	/// deformation within a line segment is tolerated.
	/// </summary>
	public float TerrainRampDeformation = 0.25f;

	/// <summary>
	/// TerrainOceanDepthBias represents how fast bodies of water will sink to
	/// the lowest depth. This is a normalized value in the closed interval
	/// <c>[0, 1]</c>. The higher the value, the more quickly ocean offsets drop.
	/// </summary>
	public float TerrainOceanDepthBias = 0.5f;

	/// <summary>
	/// Optional features of the map generation flow. All features should be on
	/// by default. Turning off features is useful for debugging.
	/// </summary>
	public Features Features =
		Features.FEATURE_TERRACE_SMOOTHING |
		Features.FEATURE_TERRACE_OFFSET |
		Features.FEATURE_TERRACE_SMOOTH_OFFSET |
		Features.FEATURE_TERRACE_OCEAN |
		Features.FEATURE_GENERATE_RAMP;

	public Config()
	{
	}

	public static Config Clamp(Config c)
	{
		return c with
		{
			TerrainElevationBias = Godot.Mathf.Clamp(c.TerrainElevationBias, 0, 1),
			TerrainTerraceSize = Godot.Mathf.Clamp(c.TerrainTerraceSize, 0, 1),
			TerrainOceanBias = Godot.Mathf.Clamp(c.TerrainOceanBias, 0, 1),
			TerrainRampDeformation = Godot.Mathf.Clamp(c.TerrainRampDeformation, 0, 1),
		};
	}
}

/// <summary>
/// Terrain encapsulates all logic needed to create a <see cref="Model.Map"/>
/// object with smooth and continuous terrain.
/// 
/// Creating e.g. resource fields, buildings, and bridges are not in-scope for
/// this generator.
/// 
/// Noise generator params may be explored using
/// https://auburn.github.io/FastNoiseLite/.
/// </summary>
public class Terrain
{
	/// <summary>
	/// k_elevation_bias_weight is a constant used to control the strength of the
	/// elevation bias. This value is used to control how responsive the terracing
	/// generation is affected by the bias. Values are within the open interval
	/// (0, inf), but sensible values should be within (1, 10].
	/// </summary>
	private static readonly float k_elevation_bias_weight = 3f;
	private static readonly float k_ocean_bias_weight = 3f;
	private static readonly float k_terrace_size_weight = 2.1f;
	private static readonly float k_ocean_depth_bias = 0.15f;

	private static readonly int k_min_ramp_width = 5;

	private readonly Godot.RandomNumberGenerator random = new();
	private readonly Godot.FastNoiseLite ocean_noise = new();
	private readonly Godot.FastNoiseLite terrace_noise = new();
	private readonly Godot.FastNoiseLite offset_noise = new();
	private readonly Godot.RandomNumberGenerator random_ocean_offset = new();

	public Terrain()
	{
		this.terrace_noise.NoiseType = Godot.FastNoiseLite.NoiseTypeEnum.SimplexSmooth;

		this.offset_noise.NoiseType = Godot.FastNoiseLite.NoiseTypeEnum.Perlin;
		this.offset_noise.Frequency = 0.05f;
		this.offset_noise.FractalType = Godot.FastNoiseLite.FractalTypeEnum.Fbm;
		this.offset_noise.FractalLacunarity = 2.7f;
		this.offset_noise.FractalWeightedStrength = 0.75f;
	}

	public void Generate(Model.Map m, Config c)
	{
		c = Config.Clamp(c);

		this.random.Seed = c.Seed;
		this.ocean_noise.Seed = (int)this.random.Randi();
		this.terrace_noise.Seed = (int)this.random.Randi();
		this.offset_noise.Seed = (int)this.random.Randi();
		this.random_ocean_offset.Seed = (ulong)this.random.Randi();

		float x = 1 - c.TerrainTerraceSize;
		float k = Terrain.k_terrace_size_weight;
		this.terrace_noise.Frequency = 0.01f * (1.0f - Godot.Mathf.Exp(-k * x)) / (1.0f - Godot.Mathf.Exp(-k));

		this.SetTerrace(m, c);
		this.SetCliffEdge(m, c);

		if (c.Features.HasFlag(Features.FEATURE_GENERATE_RAMP))
		{
			this.GenerateRamp(m, c);
		}

		this.SetCliffDistance(m, c);

		if (c.Features.HasFlag(Features.FEATURE_TERRACE_OFFSET))
		{
			this.SetOffset(m, c);
		}
	}

	private void SetCliffEdge(Model.Map m, Config c)
	{
		foreach (Model.TerrainInfo ti in Model.Terrain.ForEach(m.Terrain()).Where(
			x => !x.Flags.HasFlag(TerrainInfo.Flag.FLAG_IS_CLIFF_EDGE_LOCKED)))
		{
			// Orthogonal cliff neighbors eliminates the "corner" cliff pattern, e.g.
			//
			//   x x x
			//       x
			//
			// which should lead to more natural-looking terrain during the terrain
			// smoothing phase. These corners will still show up on the boundary of
			// three terraces (e.g. GROUND, SEA, and PLATEAU).
			foreach (Model.TerrainInfo n in Model.Terrain.ForEachNeighbor(
			m.Terrain(),
				ti.Position,
				Model.Terrain.ForEachNeighborFeatures.FEATURE_ORTHOGONAL))
			{
				if (ti.Terrace != n.Terrace)
				{
					m.Terrain().Set(
						ti.Position,
						ti with { Flags = ti.Flags | TerrainInfo.Flag.FLAG_IS_CLIFF_EDGE });
					break;
				}
			}
		}
	}

	private void GenerateRamp(Model.Map m, Config c)
	{
		int[,] terraces = new int[m.Terrain().D.X, m.Terrain().D.Y];
		foreach (Model.TerrainInfo ti in Model.Terrain.ForEach(
						m.Terrain()))
		{
			terraces[ti.Position.X, ti.Position.Y] = (int)ti.Terrace;
		}

		bool[,] closed = new bool[m.Terrain().D.X, m.Terrain().D.Y];
		bool[,] mask = new bool[m.Terrain().D.X, m.Terrain().D.Y];

		// Create (source, target, face) tuples. These are the types of ramps
		// that will be attempted to be generated by the algorithm.
		List<(
			Model.TerrainInfo.TerraceLevel source,
			Model.TerrainInfo.TerraceLevel target,
			Lib.Ramp.Face face)> cliff_edges = [];
		for (var target = Model.TerrainInfo.TerraceLevel.TERRACE_LEVEL_GROUND; target < Model.TerrainInfo.TerraceLevel.Max(); target++)
		{
			for (var source = target + 1; source <= Model.TerrainInfo.TerraceLevel.Max(); source++)
			{
				foreach (Lib.Ramp.Face f in Lib.Ramp.Registry.SupportedFaces())
				{
					cliff_edges.Add((source, target, f));
				}
			}
		}

		List<Model.ContourInfo> cs = [];

		// Get all unvisited cells which may be viable ramps facing a specific
		// direction. 
		foreach ((
			Model.TerrainInfo.TerraceLevel source,
			Model.TerrainInfo.TerraceLevel target,
			Lib.Ramp.Face face) in cliff_edges)
		{
			Array.Clear(mask);

			foreach (Model.TerrainInfo ti in Model.Terrain.ForEach(
				m.Terrain()).Where(x => x.Flags.HasFlag(Model.TerrainInfo.Flag.FLAG_IS_CLIFF_EDGE)))
			{
				mask[ti.Position.X, ti.Position.Y] = true;
			}

			foreach (List<Vector2I> s in Lib.Algorithms.Contour.Get(mask))
			{
				// Enforce contours run clockwise around the higher terrace.
				List<Vector2I> raw = Lib.Algorithms.Contour.ForceHelicity(terraces, s);

				// The contour may already have ramps allocated along it. Extract
				// contiguous substrings of the contour to be used for finding
				// additional ramps.
				List<List<Vector2I>> unallocated = [];
				int? head = null;
				int? tail = null;

				for (int i = 0; i < raw.Count; i++)
				{
					TerrainInfo ti = m.Terrain().Get(raw[i]);
					bool is_candidate =
						// Cell is on the correct terrace level.
						ti.Terrace == source &&
						// Cell can no longer be edited.
						!ti.Flags.HasFlag(Model.TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED) &&
						// Cell has not been previously edited as part of another ramp.
						!closed[ti.Position.X, ti.Position.Y];

					if (is_candidate)
					{
						if (head == null)
						{
							head = i;
						}
						else
						{
							tail = i;
						}
					}
					else
					{
						if (head != null && tail != null)
						{
							unallocated.Add(raw.Slice(head.Value, tail.Value - head.Value + 1));
						}
						head = null;
						tail = null;
					}
				}

				// Add remaining elements of the raw contour if they exist.
				if (head != null && tail != null)
				{
					unallocated.Add(raw.Slice(head.Value, tail.Value - head.Value + 1));
				}

				foreach (List<Vector2I> u in unallocated)
				{
					ContourInfo uc = new ContourInfo
					{
						Source = source,
						Target = target,
						Face = face,
						Segment = u,
					};

					foreach (ContourInfo line in Lib.Algorithms.LineDetector.Get(
						uc,
						4 * c.TerrainRampDeformation * Lib.Algorithms.LineDetector.k_epsilon).Where(
							x => x.Segment.Count >= Generator.Terrain.k_min_ramp_width))
					{
						(
							Model.ContourInfo ramp,
							List<TerrainInfo> mutations) = Lib.Ramp.Registry.Diff(
								m.Terrain(),
								line);

						if (ramp.Segment.Count >= Generator.Terrain.k_min_ramp_width)
						{
							foreach (Model.TerrainInfo ti in mutations)
							{
								closed[ti.Position.X, ti.Position.Y] = true;
								m.Terrain().Set(ti.Position, ti);
							}

							// May changed terrace values of adjacent cells, which means the
							// the cliff edges may have changed.
							//
							// TODO(minkezhang): Check if we can skip setting the cliff edge
							// for all cells -- perhaps just the neighbors of the mutations
							// that are not mutations themselves?
							this.SetCliffEdge(m, c);

							cs.Add(ramp);
						}
					}
				}
			}
		}

		m.Terrain().Contours().Set(cs);

		if (c.Features.HasFlag(Features.FEATURE_TERRACE_SMOOTHING))
		{
			this.SmoothTerrace(m, c);
		}
	}

	/// <summary>
	/// SmoothTerrace removes jagged extrusions from the main mass of terraces.
	/// We want to deterministically avoid e.g.
	///
	/// <code>
	///     x
	///   xxxx
	/// </code>
	///
	/// terraces; we'll use a neighbor average to smooth out these cells using
	/// a weighted mode filter.
	///
	/// The filter works by checking each cell and replacing the terrace value
	/// with the most commonly-occurring terrace value of its neighbors. This
	/// allows for smoothing out terrace values on the boundary of three or more
	/// terraces.
	/// </summary>
	private void SmoothTerrace(Model.Map m, Config c)
	{
		// Because the filter smooths out cells iteratively, we need to run this
		// operation until the output is stable.
		bool changed = false;
		Span<int> weights = stackalloc int[Model.TerrainInfo.TerraceLevel.N()];

		do
		{
			changed = false;
			foreach (Model.TerrainInfo ti in Model.Terrain.ForEach(m.Terrain()))
			{
				weights.Clear();

				foreach (Model.TerrainInfo n in Model.Terrain.ForEachNeighbor(m.Terrain(), ti.Position))
				{
					int d = ti.Position.DistanceSquaredTo(n.Position) == 1 ? 2 : 1;
					weights[(int)n.Terrace] += d;
				}

				Model.TerrainInfo.TerraceLevel plurality_terrace = TerrainInfo.TerraceLevel.TERRACE_LEVEL_SEA;
				for (
					Model.TerrainInfo.TerraceLevel i = TerrainInfo.TerraceLevel.TERRACE_LEVEL_GROUND;
					i <= Model.TerrainInfo.TerraceLevel.Max();
					i++)
				{
					if (weights[(int)i] > weights[(int)plurality_terrace])
					{
						plurality_terrace = i;
					}
				}

				if (
					!ti.Flags.HasFlag(TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED) &&
					weights[(int)ti.Terrace] < weights[(int)plurality_terrace])
				{
					// Modify neighbors in-place; modifying in batches can cause
					// oscillatory behavior.
					m.Terrain().Set(ti.Position, ti with { Terrace = plurality_terrace });
					changed = true;
				}
			}
		} while (changed);
	}

	/// <summary>
	/// SetTerrace will set the map terrace levels. All cells after calling this
	/// function will have a non-null terrace value.
	/// </summary>
	private void SetTerrace(Model.Map m, Config c)
	{
		float elevation_bias = Godot.Mathf.Lerp(-1, 1, c.TerrainElevationBias);
		float p = Godot.Mathf.Pow(
			Generator.Terrain.k_elevation_bias_weight,
			Math.Abs(elevation_bias));

		foreach (Model.TerrainInfo ti in Model.Terrain.ForEach(m.Terrain()).Where(
			x => !x.Flags.HasFlag(Model.TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED)))
		{
			float tn = this.terrace_noise.GetNoise2D(ti.Position.X, ti.Position.Y);
			float normalized_tn = Godot.Mathf.InverseLerp(-1, 1, tn);

			if (elevation_bias > 0)
			{
				normalized_tn = 1 - Godot.Mathf.Pow(1 - normalized_tn, p);
			}
			else if (elevation_bias < 0)
			{
				normalized_tn = Godot.Mathf.Pow(normalized_tn, p);
			}
			m.Terrain().Set(
				ti.Position,
				ti with
				{
					Terrace = (Model.TerrainInfo.TerraceLevel)Godot.Mathf.Clamp(
						Math.Floor(
							normalized_tn * Model.TerrainInfo.TerraceLevel.N()),
						0,
						Model.TerrainInfo.TerraceLevel.N() - 1),
				});
		}
		if (c.Features.HasFlag(Features.FEATURE_TERRACE_OCEAN))
		{
			this.GenerateOcean(m, c);
		}

		if (c.Features.HasFlag(Features.FEATURE_TERRACE_SMOOTHING))
		{
			this.SmoothTerrace(m, c);
		}
	}

	private void GenerateOcean(Model.Map m, Config c)
	{
		float ocean_bias = Godot.Mathf.Lerp(-1, 1, 1 - c.TerrainOceanBias);
		float p = Godot.Mathf.Pow(
			Generator.Terrain.k_ocean_bias_weight,
			Math.Abs(ocean_bias));

		foreach (Model.TerrainInfo ti in Model.Terrain.ForEach(m.Terrain()).Where(
			x => !x.Flags.HasFlag(Model.TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED)))
		{
			float on = this.ocean_noise.GetNoise2D(ti.Position.X, ti.Position.Y);
			float normalized_on = Godot.Mathf.InverseLerp(-1, 1, on);

			if (ocean_bias > 0)
			{
				normalized_on = 1 - Godot.Mathf.Pow(1 - normalized_on, p);
			}
			else if (ocean_bias < 0)
			{
				normalized_on = Godot.Mathf.Pow(normalized_on, p);
			}

			TerrainInfo.TerraceLevel terrace = (TerrainInfo.TerraceLevel)(int)Godot.Mathf.Clamp(
				Math.Floor(
					normalized_on * 2),
				0, 1);

			// Emulate "flooding" the lowest tier with water. This means that there
			// may be multi-terrace jumps in the elevation between SEA and PLATEAU.
			if (
				terrace == TerrainInfo.TerraceLevel.TERRACE_LEVEL_SEA &&
				ti.Terrace == TerrainInfo.TerraceLevel.TERRACE_LEVEL_GROUND)
			{
				m.Terrain().Set(ti.Position, ti with { Terrace = terrace });
			}
		}
	}

	/// <summary>
	/// SetOffset will set the map height levels relative to their underlying
	/// terrace.
	/// </summary>
	private void SetOffset(Model.Map m, Config c)
	{
		// Set initial height levels based if the cells are not too close to cliff
		// edge.
		foreach (Model.TerrainInfo ti in Model.Terrain.ForEach(m.Terrain()).Where(
			x => x.Flags.HasFlag(Model.TerrainInfo.Flag.FLAG_IS_CLIFF_EDGE)))
		{
			foreach (Model.TerrainInfo n in Model.Terrain.ForEachNeighbor(m.Terrain(), ti.Position).Where(
				x => !x.Flags.HasFlag(Model.TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED)))
			{
				m.Terrain().Set(n.Position, n with
				{
					Offset = 0,
					Flags = n.Flags | Model.TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED,
				});
			}
		}

		foreach (Model.TerrainInfo ti in Model.Terrain.ForEach(m.Terrain()).Where(
		x => !x.Flags.HasFlag(Model.TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED)))
		{
			float hn = this.offset_noise.GetNoise2D(ti.Position.X, ti.Position.Y);
			int offset = (int)Godot.Mathf.Clamp(
				Math.Floor(
					// Allow for more local elevation fluctuations at the extreme ends
					// of the allowed ranges.
					Godot.Mathf.InverseLerp(
						-0.5,
						0.5,
						hn) * (2 * c.KTerrainMaxTerraceVariation + 1)),
				0,
				2 * c.KTerrainMaxTerraceVariation
			) - c.KTerrainMaxTerraceVariation;

			// Set ocean depth pressure.
			if (ti.Terrace == TerrainInfo.TerraceLevel.TERRACE_LEVEL_SEA)
			{
				int depth = c.KTerrainMaxTerraceVariation;
				if (ti.CliffDistance != null)
				{
					// Pressure the elevation downwards the further a cell is from the
					// nearest landmass.
					depth = (int)ti.CliffDistance / 4;

					float decayRate = Terrain.k_ocean_depth_bias * Math.Clamp(c.TerrainOceanDepthBias, 0, 1);

					if (
						this.random_ocean_offset.Randf() < Mathf.Exp(-(float)ti.CliffDistance * decayRate))
					{
						depth = 0;
					}
				}
				offset = Math.Clamp(
					offset - depth,
					-c.KTerrainMaxTerraceVariation,
					c.KTerrainMaxTerraceVariation);
			}

			m.Terrain().Set(
				ti.Position,
				ti with
				{
					// Take into account any offsets already added, e.g. during ramp
					// generation.
					Offset = Math.Clamp(
						ti.Offset + offset,
						-c.KTerrainMaxTerraceVariation,
						c.KTerrainMaxTerraceVariation),
				});
		}

		if (c.Features.HasFlag(Features.FEATURE_TERRACE_SMOOTH_OFFSET))
		{
			this.SmoothOffset(m, c);
		}
	}

	/// <summary>
	/// SmoothOffset will blend offsets such that no adjacent cells have more than
	/// a total elevation offset of one.
	/// 
	/// Terraces are modeled as having five elevation levels in the closed
	/// interval [-2, 2]. Terrace levels may change during this process to ensure
	/// a smooth transition.
	/// </summary>
	private void SmoothOffset(Model.Map m, Config c)
	{
		// Because the filter smooths out cells iteratively, we need to run this
		// operation until the output is stable.
		bool changed = false;

		int[,] heights = new int[m.Terrain().D.X, m.Terrain().D.Y];
		foreach (Model.TerrainInfo ti in Model.Terrain.ForEach(m.Terrain()))
		{
			heights[ti.Position.X, ti.Position.Y] = (int)ti.Terrace * c.KTerrainTerraceElevation + (int)ti.Offset + c.KTerrainMaxTerraceVariation;
		}

		do
		{
			changed = false;
			foreach (
				Model.TerrainInfo ti in Model.Terrain.ForEach(m.Terrain()).Where(
					x => !x.Flags.HasFlag(TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED)))
			{
				int hti = heights[ti.Position.X, ti.Position.Y];
				int v = hti;
				int max = hti;
				int min = hti;

				List<Model.TerrainInfo> neighbors = Model.Terrain.ForEachNeighbor(
					m.Terrain(), ti.Position).Where(
						x => !x.Flags.HasFlag(TerrainInfo.Flag.FLAG_IS_CLIFF_EDGE)).ToList();

				int d = neighbors.Count + 1;

				foreach (Model.TerrainInfo n in neighbors)
				{
					int hn = heights[n.Position.X, n.Position.Y];
					v += hn;
					max = Math.Max(max, hn);
					min = Math.Min(min, hn);

					// Weigh the locked cells more to ensure smooth transition.
					//
					// TODO(minkezhang): Check if there is a way to guarantee this
					// behavior.
					if (n.Flags.HasFlag(TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED))
					{
						v += hn;
						d += 1;
					}
				}
				v = (int)Godot.Mathf.Round((float)v / d);

				if (heights[ti.Position.X, ti.Position.Y] != v)
				{
					changed = true;
					heights[ti.Position.X, ti.Position.Y] = Math.Clamp(v, min - 1, max + 1);
				}
			}
		} while (changed);

		foreach (Model.TerrainInfo ti in Model.Terrain.ForEach(m.Terrain()))
		{
			m.Terrain().Set(ti.Position, ti with
			{
				Terrace = (Model.TerrainInfo.TerraceLevel)(heights[ti.Position.X, ti.Position.Y] / c.KTerrainTerraceElevation),
				Offset = (heights[ti.Position.X, ti.Position.Y] % c.KTerrainTerraceElevation) - c.KTerrainMaxTerraceVariation,
			});
		}
	}

	/// <summary>
	/// SetCliffDistance will set a cell's distance to the nearest cliff of the
	/// same terrace level. All cells after calling this function will have a
	/// non-null terrace value.
	/// </summary>
	private void SetCliffDistance(Model.Map m, Config c)
	{
		Queue<Godot.Vector2I> open = new();

		// Populate the initial cliff edges. We consider a cell to be a terrace
		// cliff if the cell has at least one adjacent orthogonal cell which is on a
		// different terrace level.
		foreach (Model.TerrainInfo ti in Model.Terrain.ForEach(m.Terrain()))
		{
			if (ti.Flags.HasFlag(Model.TerrainInfo.Flag.FLAG_IS_CLIFF_EDGE))
			{
				open.Enqueue(ti.Position);
				m.Terrain().Set(ti.Position, ti with { CliffDistance = 0 });
			}
			else
			{
				m.Terrain().Set(ti.Position, ti with { CliffDistance = null });
			}
		}

		// Run BFS over the map, flood-filling the rest of the cliff distances based
		// on Chebyshev distance from the nearest cliff face.
		Godot.Vector2I p;
		while (open.TryDequeue(out p))
		{
			Model.TerrainInfo ti = m.Terrain().Get(p);

			// Because we are calculating Chebyshev distance and we are using BFS, all
			// cells closer than the current cell are guaranteed to be closer to the
			// cliff, and there is no need to update the cell in later passes. 
			foreach (Model.TerrainInfo n in Model.Terrain.ForEachNeighbor(m.Terrain(), p))
			{
				if (ti.Terrace == n.Terrace && n.CliffDistance == null)
				{
					open.Enqueue(n.Position);
					m.Terrain().Set(n.Position, n with { CliffDistance = ti.CliffDistance!.Value + 1 });
				}
			}
		}
	}
}