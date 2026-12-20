using System;
using System.Collections.Generic;
using System.Dynamic;
using System.Runtime.InteropServices;

namespace DF.X.TileMap.Model;

/// <summary>
/// TerrainInfo represents the terrain data at each cell of a game map. DownFlux
/// will assume this data is immutable after being set.
/// </summary>
public struct TerrainInfo
{
  /// <summary>
  /// Terrace is the coarse-grain elevation level of a cell. Generally, this is
  /// used to distinguish between "cliff" faces. A value of 0 represents a
  /// body of water. Valid values are within the interval [0, inf).
  /// </summary>
  public int? Terrace { get; internal set; }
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
  public int? Offset { get; internal set; }

  /// <summary>
  /// Real represents if the cell actually exists or is a "pseudo"-cell outside
  /// the bounds of the map.
  /// </summary>
  public bool Real { get; internal set; } = true;

  /// <summary>
  /// We will treat position as the same rendered order, i.e. positive y values
  /// are oriented south.
  /// </summary>
  public Godot.Vector2I Position { get; internal set; }

  public TerrainInfo() { }
}

public class Terrain
{
  public Godot.Vector2I D { get; internal set; }
  public TerrainInfo[,] data;

  public Terrain(Godot.Vector2I d)
  {
    this.D = d;
    this.data = new TerrainInfo[d.X, d.Y];
    this.clear();
  }

  /// <summary>
  /// Set sets the terrain information for a specific cell.
  /// 
  /// DownFlux assumes this data is immutable after initial construction.
  /// </summary>
  public void Set(
    Godot.Vector2I p,
    int? terrace,
    int? cliff_distance,
    int? offset)
  {
    this.data[p.X, p.Y].Terrace = terrace;
    this.data[p.X, p.Y].CliffDistance = cliff_distance;
    this.data[p.X, p.Y].Offset = offset;
  }

  public TerrainInfo Get(Godot.Vector2I p)
  {
    return this.data[p.X, p.Y];
  }

  public static IEnumerable<TerrainInfo> ForEach(Terrain source)
  {
    for (int i = 0; i < source.data.GetLength(0); i++)
    {
      for (int j = 0; j < source.data.GetLength(1); j++)
      {
        yield return source.Get(new Godot.Vector2I(i, j));
      }
    }
  }

  public static IEnumerable<TerrainInfo> ForEachNeighbor(Terrain source, Godot.Vector2I p)
  {
    for (int i = -1; i <= 1; i++)
    {
      for (int j = -1; j <= 1; j++)
      {
        if (i == 0 && j == 0)
        {
          continue;
        }
        if (p.X + i < 0 || p.X + i >= source.D.X || p.Y + j < 0 || p.Y + j >= source.D.Y)
        {
          TerrainInfo reference = source.Get(new(Math.Clamp(p.X + i, 0, source.D.X - 1), Math.Clamp(p.Y + j, 0, source.D.Y - 1)));
          yield return new TerrainInfo
          {
            Position = p,
            Terrace = reference.Terrace,
            CliffDistance = reference.CliffDistance,
            Offset = reference.Offset,
            Real = false,
          };
        }
        else
        {
          yield return source.Get(new Godot.Vector2I(p.X + i, p.Y + j));
        }
      }
    }
  }

  internal void clear()
  {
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
    this.terrain.clear();
  }

  public Godot.Vector2I D() => this.terrain.D;
  public Terrain Terrain() => this.terrain;
}