using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Reflection;

namespace DF.X.TileMap.Model;

public static class TerraceLevelExtension
{
	extension(TerrainInfo.TerraceLevel level)
	{
		public static int N()
		{
			return (int)Max() + 1;
		}

		public static TerrainInfo.TerraceLevel Max()
		{
			return Enum.GetValues<TerrainInfo.TerraceLevel>().Max();
		}
	}
}

/// <summary>
/// TerrainInfo represents the terrain data at each cell of a game map. DownFlux
/// will assume this data is immutable after being set.
/// </summary>
public struct TerrainInfo
{
	/// <summary>
	/// TerraceLevel is a course-grain elevation marker for the map. The name
	/// is suggestive of the method by which it is created (i.e. terracing
	/// Perlin noise). We are hard-coding the terrace levels to four levels, but
	/// this may be changed in the future.
	/// </summary>
	public enum TerraceLevel
	{
		TERRACE_LEVEL_SEA,
		TERRACE_LEVEL_GROUND,
		TERRACE_LEVEL_PLATEAU,
		TERRACE_LEVEL_MOUNTAIN,
	}

	public Model.Ramp.Direction ValidRampFaces { get; internal set; }

	public bool IsCliffEdge { get; internal set; }

	/// <summary>
	/// Terrace is the coarse-grain elevation level of a cell. Generally, this is
	/// used to distinguish between "cliff" faces. A value of 0 represents a
	/// body of water. Valid values are within the interval [0, inf).
	/// </summary>
	public TerraceLevel? Terrace { get; internal set; }
	/// <summary>
	/// CliffDistance is the Chebyshev distance to the nearest cliff of the same
	/// terrace level.
	/// 
	/// Consider the terrace boundary
	/// 
	/// <code>
	///   1 1 2 2
	/// </code>
	/// 
	/// Here, we will need to render a cliff sprite between the adjacent <c>1</c>
	/// and <c>2</c> cells. The cliff distance for this will be
	/// 
	/// <code>
	///   1 0 0 1
	/// </code>
	/// </summary>
	/// 
	/// Valid values are within the interval [0, inf).
	public int? CliffDistance { get; internal set; }

	/// <summary>
	/// Offset is the height of the cell relative to its terrace.
	/// </summary>
	public int? Offset { get; internal set; } = 0;

	/// <summary>
	/// We will treat position as the same rendered order, i.e. positive y values
	/// are oriented south.
	/// </summary>
	public Godot.Vector2I Position { get; internal set; }

	public TerrainInfo() { }
}

/// <summary>
/// A contour is a sequence of cells within a map. This contour will face the
/// target of the two terrace levels, indicating how ramp structures will be
/// oriented. A cliff ramp must be entirely contained within a single contour.
/// </summary>
public struct ContourInfo
{
	public enum Face
	{
		FACE_NONE,
		FACE_NORTH,
		FACE_NORTHEAST,
		FACE_EAST,
		FACE_SOUTHEAST,
		FACE_SOUTH,
		FACE_SOUTHWEST,
		FACE_WEST,
		FACE_NORTHWEST,
	}

	public Model.TerrainInfo.TerraceLevel Source { get; internal set; }
	public Model.TerrainInfo.TerraceLevel Target { get; internal set; }
	public Face Open { get; internal set; }
	public List<Godot.Vector2I> Segment { get; internal set; } = new();

	public ContourInfo() { }
}

public class Contours
{
	private List<ContourInfo> contours = new();

	internal void Set(List<ContourInfo> contours)
	{
		this.contours = contours.Select(c => c with { }).ToList();
	}

	public static IEnumerable<ContourInfo> ForEach(Contours source)
	{
		foreach (ContourInfo c in source.contours)
		{
			yield return c;
		}
	}

	internal void Clear()
	{
		this.contours = new();
	}
}

public class Terrain
{
	[Flags]
	public enum ForEachNeighborFeatures
	{
		FEATURE_NONE = 0,
		FEATURE_ORTHOGONAL = 1 << 1,
		FEATURE_DIAGONAL = 1 << 2,
		FEATURE_DEFAULT = FEATURE_NONE | FEATURE_ORTHOGONAL | FEATURE_DIAGONAL,
	}

	public Godot.Vector2I D { get; internal set; }
	private TerrainInfo[,] data;
	private Contours contours = new();
	public Terrain(Godot.Vector2I d)
	{
		this.D = d;
		this.data = new TerrainInfo[d.X, d.Y];
		this.Clear();
	}

	/// <summary>
	/// Set sets the terrain information for a specific cell.
	/// 
	/// DownFlux assumes this data is immutable after initial construction.
	/// </summary>
	public void Set(
		Godot.Vector2I p,
		TerrainInfo ti)
	{
		this.data[p.X, p.Y] = ti with { Position = p };
	}

	public Contours Contours()
	{
		return this.contours;
	}

	public TerrainInfo Get(Godot.Vector2I p)
	{
		return this.data[p.X, p.Y];
	}

	public static IEnumerable<TerrainInfo> ForEach(Terrain source, Godot.Vector2I start = new())
	{
		for (int i = start.X; i < source.data.GetLength(0); i++)
		{
			for (int j = start.Y; j < source.data.GetLength(1); j++)
			{
				yield return source.Get(new Godot.Vector2I(i, j));
			}
		}
	}

	public static IEnumerable<TerrainInfo> ForEachNeighbor(
		Terrain source,
		Godot.Vector2I p,
		Terrain.ForEachNeighborFeatures features = Terrain.ForEachNeighborFeatures.FEATURE_DEFAULT)
	{
		for (int i = -1; i <= 1; i++)
		{
			for (int j = -1; j <= 1; j++)
			{
				if (!features.HasFlag(ForEachNeighborFeatures.FEATURE_ORTHOGONAL) && i * i + j * j == 1)
				{
					continue;
				}

				if (!features.HasFlag(ForEachNeighborFeatures.FEATURE_DIAGONAL) && i * i + j * j == 2)
				{
					continue;
				}

				if (i == 0 && j == 0)
				{
					continue;
				}

				// OOB
				if (p.X + i < 0 || p.X + i >= source.D.X || p.Y + j < 0 || p.Y + j >= source.D.Y)
				{
					continue;
				}
				yield return source.Get(new Godot.Vector2I(p.X + i, p.Y + j));
			}
		}
	}

	internal void Clear()
	{
		this.contours.Clear();
		for (int i = 0; i < this.data.GetLength(0); i++)
		{
			for (int j = 0; j < this.data.GetLength(1); j++)
			{
				this.data[i, j] = new TerrainInfo
				{
					Position = new Godot.Vector2I(i, j),
				};
			}
		}
	}
}

/// <summary>
/// Map is a logical object representing all location-based data for a game
/// state. This includes
/// 
/// <list type="bullet">
///   <item><description>terrain height</description></item>
///   <item><description>buildings and obstacles</description></item>
///   <item><description>units and other entity locales</description></item>
/// </list> 
/// </summary>
public class Map
{
	public Terrain terrain;

	public Map(Godot.Vector2I d)
	{
		this.terrain = new(d);
	}

	public void Clear()
	{
		this.terrain.Clear();
	}

	public Godot.Vector2I D() => this.terrain.D;
	public Terrain Terrain() => this.terrain;
}