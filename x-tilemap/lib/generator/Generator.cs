using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using DF.X.TileMap.Model;
using Godot;

namespace DF.X.TileMap.Lib.Generator;

[Flags]
public enum Features
{
	FEATURE_NONE = 0,
	FEATURE_TERRACE_SMOOTHING = 1 << 1,
	FEATURE_TERRACE_OFFSET = 1 << 2,
	FEATURE_TERRACE_OCEAN = 1 << 3,
	FEATURE_GENERATE_RAMP = 1 << 4,
	FEATURE_X_DEBUG = 1 << 5,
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
	/// TerrainMaxTerraceVariation represents the maximum relative elevation
	/// change with respect to a terrace. Setting to <c>2</c> means the height
	/// delta is in the closed interval <c>[-2, 2]</c>.
	/// </summary>
	public readonly int TerrainMaxTerraceVariation = 2;
	public readonly int TerrainTerraceElevation = 5;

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
	/// Optional features of the map generation flow. All features should be on
	/// by default. Turning off features is useful for debugging.
	/// </summary>
	public Features Features =
		Features.FEATURE_TERRACE_SMOOTHING |
		Features.FEATURE_TERRACE_OFFSET |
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

	private static readonly int k_min_ramp_width = 5;

	private readonly Godot.RandomNumberGenerator random = new();
	private readonly Godot.FastNoiseLite ocean_noise = new();
	private readonly Godot.FastNoiseLite terrace_noise = new();
	private readonly Godot.FastNoiseLite offset_noise = new();

	public Terrain()
	{
		this.terrace_noise.NoiseType = Godot.FastNoiseLite.NoiseTypeEnum.SimplexSmooth;

		this.offset_noise.NoiseType = Godot.FastNoiseLite.NoiseTypeEnum.Perlin;
		this.offset_noise.Frequency = 0.07f;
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

		float x = 1 - c.TerrainTerraceSize;
		float k = Terrain.k_terrace_size_weight;
		this.terrace_noise.Frequency = 0.01f * (1.0f - Godot.Mathf.Exp(-k * x)) / (1.0f - Godot.Mathf.Exp(-k));

		this.SetTerrace(m, c);
		this.SetCliffEdge(m, c);

		if (c.Features.HasFlag(Features.FEATURE_GENERATE_RAMP))
		{
			this.SetRampFace(m, c);
			this.GenerateRamp(m, c);
		}

		this.SetCliffDistance(m, c);

		if (c.Features.HasFlag(Features.FEATURE_TERRACE_OFFSET))
		{
			this.SetOffset(m, c);
		}
	}

	private void SetRampFace(Model.Map m, Config c)
	{
		foreach (Model.TerrainInfo ti in Model.Terrain.ForEach(m.Terrain()))
		{
			if (ti.IsCliffEdge)
			{
				Lib.Ramp.Direction d = Lib.Ramp.Lookup.Check(m.Terrain(), ti);
				m.Terrain().Set(ti.Position, ti with { ValidRampFaces = d });
			}
		}
	}

	private void SetCliffEdge(Model.Map m, Config c)
	{
		foreach (Model.TerrainInfo ti in Model.Terrain.ForEach(m.Terrain()))
		{
			foreach (Model.TerrainInfo n in Model.Terrain.ForEachNeighbor(
				m.Terrain(),
				ti.Position,
				Model.Terrain.ForEachNeighborFeatures.FEATURE_ORTHOGONAL))
			{
				if (ti.Terrace != n.Terrace)
				{
					m.Terrain().Set(ti.Position, ti with { IsCliffEdge = true });
					break;
				}
			}
		}
	}

	private void GenerateRamp(Model.Map m, Config c)
	{
		List<Model.ContourInfo> cs = [];

		bool[,] closed = new bool[m.Terrain().D.X, m.Terrain().D.Y];
		bool[,] mask = new bool[m.Terrain().D.X, m.Terrain().D.Y];

		// Create (source, target, direction) tuples. These are the types of ramps
		// that will be attempted to be generated by the algorithm.
		List<(Model.TerrainInfo.TerraceLevel source, Model.TerrainInfo.TerraceLevel target, Lib.Ramp.Direction d)> edges = [];
		for (var target = Model.TerrainInfo.TerraceLevel.TERRACE_LEVEL_GROUND; target < Model.TerrainInfo.TerraceLevel.Max(); target++)
		{
			for (var source = target + 1; source <= Model.TerrainInfo.TerraceLevel.Max(); source++)
			{
				foreach (Lib.Ramp.Direction d in new List<Lib.Ramp.Direction>{
				Lib.Ramp.Direction.RAMP_CANDIDATE_NORTH_NW | Ramp.Direction.RAMP_CANDIDATE_NORTH_NE,
				Lib.Ramp.Direction.RAMP_CANDIDATE_SOUTH_SE | Ramp.Direction.RAMP_CANDIDATE_SOUTH_SW,
				})
				{
					edges.Add((source, target, d));
				}
			}
		}

		foreach ((
			Model.TerrainInfo.TerraceLevel source,
			Model.TerrainInfo.TerraceLevel target,
			Lib.Ramp.Direction direction) in edges)
		{
			Array.Clear(mask);

			foreach (Model.TerrainInfo ti in Model.Terrain.ForEach(
				m.Terrain()).Where(
					x => (x.Terrace == source) && (
						!closed[x.Position.X, x.Position.Y])))
			{
				bool is_candidate = Lib.Ramp.Lookup.Check(m.Terrain(), ti) > 0;
				// bool is_candidate = Lib.Ramp.Lookup.Check(m.Terrain(), ti).HasFlag(d);
				closed[ti.Position.X, ti.Position.Y] = is_candidate;
				mask[ti.Position.X, ti.Position.Y] = is_candidate;
			}

			// Enforce contours run clockwise around the higher terrace. This allows
			// for us to consider ramp directions in the "normal" order, i.e. N to NE
			// to E etc.
			foreach (List<Godot.Vector2I> s in Lib.Algorithms.Contour.Get(mask))
			{
				// Check the left side of the start of the contour. We can check the
				// concavity of the contour relative to its surroundings by checking
				// if the test cells are lower than the terrace level of the contour.
				//
				//   0 0 0
				//   c c c
				//   1 1 1
				//
				// This diagram assumes we are on the normal, non-inverted XY plane;
				// increasing y-values go up.
				//
				// Adjacent cells in the contour list are
				// 
				//   1. guaranteed to be neighbors in 2D space; and
				//   2. guaranteed to be a non-looping line segment.
				//
				// The contour is always on the higher terrace, and we arbitrarily
				// enforce that the contour must be clockwise, i.e. the first element
				// should be on the left side of this example. If this is  not the case,
				// we reverse the order of the contour. 
				if (s.Count >= 2)
				{
					Vector2I d = s[1] - s[0];
					Vector2I n = new Vector2I(-Math.Sign(d.Y), Math.Sign(d.X));

					Vector2I target_a = s[0] + n;
					Vector2I target_b = s[1] + n;

					// It is possible that the test points are out of bounds; in this case
					// we reverse the normal and invert the check.
					bool is_oob_a = target_a.X < 0 || target_a.Y < 0 || target_a.X >= m.Terrain().D.X || target_a.Y >= m.Terrain().D.Y;
					bool is_oob_b = target_b.X < 0 || target_b.Y < 0 || target_b.X >= m.Terrain().D.X || target_b.Y >= m.Terrain().D.Y;

					bool reversed = false;
					if (is_oob_a && is_oob_b)
					{
						reversed = true;

						target_a = s[0] - n;
						target_b = s[1] - n;

						is_oob_a = target_a.X < 0 || target_a.Y < 0 || target_a.X >= m.Terrain().D.X || target_a.Y >= m.Terrain().D.Y;
						is_oob_b = target_b.X < 0 || target_b.Y < 0 || target_b.X >= m.Terrain().D.X || target_b.Y >= m.Terrain().D.Y;
					}

					bool is_counterclockwise = reversed ^ (
						(
							!is_oob_a && m.Terrain().Get(s[0]).Terrace > m.Terrain().Get(target_a).Terrace) || (
							!is_oob_b && m.Terrain().Get(s[0]).Terrace > m.Terrain().Get(target_b).Terrace));

					if (is_counterclockwise)
					{
						s.Reverse();
					}
				}

				cs.Add(new Model.ContourInfo
				{
					Source = source,
					Target = target,
					Open = direction,
					Segment = s,
				});
			}
		}

		List<ContourInfo> ds = cs.SelectMany(
			x => Algorithms.LineDetector.Get(
				x,
				4 * c.TerrainRampDeformation * Algorithms.LineDetector.k_epsilon)
		).Where(x => x.Segment.Count >= Generator.Terrain.k_min_ramp_width).ToList();
		m.Terrain().Contours().Set(ds);

		// TODO(minkezhang): Filter contours by face.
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
					weights[(int)n.Terrace!.Value] += d;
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

				if (weights[(int)ti.Terrace!.Value] < weights[(int)plurality_terrace])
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

		foreach (Model.TerrainInfo ti in Model.Terrain.ForEach(m.Terrain()))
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

		foreach (Model.TerrainInfo ti in Model.Terrain.ForEach(m.Terrain()))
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
			if (terrace == TerrainInfo.TerraceLevel.TERRACE_LEVEL_SEA && ti.Terrace == TerrainInfo.TerraceLevel.TERRACE_LEVEL_GROUND)
			{
				m.Terrain().Set(ti.Position, ti with { Terrace = terrace });
			}
		}
	}

	/// <summary>
	/// SetOffset will set the map height levels relative to their underlying
	/// terrace.
	/// 
	/// Currently, there may be cells whose offsets remain null after calling
	/// this function.
	/// 
	/// TODO(minkezhang): Implement height blending in this function to ensure
	/// all cells have a non-null offset value.
	/// </summary>
	/// <param name="m"></param>
	private void SetOffset(Model.Map m, Config c)
	{
		// Set initial height levels based if the cells are not too close to cliff
		// edge.
		foreach (Model.TerrainInfo ti in Model.Terrain.ForEach(m.Terrain()))
		{
			float hn = this.offset_noise.GetNoise2D(ti.Position.X, ti.Position.Y);
			int offset = (int)Godot.Mathf.Clamp(
				Math.Floor(
					// Allow for more local elevation fluctuations at the extreme ends
					// of the allowed ranges.
					Godot.Mathf.InverseLerp(
						-0.5,
						0.5,
						hn) * (2 * c.TerrainMaxTerraceVariation + 1)),
				0,
				2 * c.TerrainMaxTerraceVariation
			) - c.TerrainMaxTerraceVariation;

			int? h = null;

			// Only directly set the elevation if the variance is able to be blended
			// back into the cliff edge.
			// 
			// If there is a map with a single terrace, there are no cliffs, and all
			// CliffDistance values will remain nil. We want to handle this corner
			// case explicitly.
			if (ti.CliffDistance == null || ti.CliffDistance.Value > Math.Abs(offset))
			{
				h = offset;
			}

			m.Terrain().Set(ti.Position, ti with { Offset = h });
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
		// cliff if the cell has at least one orthogonal cell which is on a
		// different terrace level.
		//
		// For the most part, this eliminates the "corner" cliff pattern, e.g.
		//
		//   x x x
		//       x
		//
		// which should lead to more natural-looking terrain during the healing
		// and cliff generation phases. These corners will still show up on the
		// boundary of three terraces (e.g. ground, sea, and plateau).
		foreach (Model.TerrainInfo ti in Model.Terrain.ForEach(m.Terrain()))
		{
			if (ti.IsCliffEdge)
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