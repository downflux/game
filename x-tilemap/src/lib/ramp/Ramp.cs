using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace DF.X.TileMap.Lib.Ramp;

/// <summary>
/// Face represents the direction in which the ramp opens up. We define this
/// direction as the vector with tail on a cell of the higher terrace,
/// pointing towards the lower terrace.
/// 
/// Note that this is defined for normal, non-inverted-Y coordinates. That is,
/// a <c>FACE_NORTH</c> ramp will actually point down on the screen as drawn in
/// Godot.
/// </summary>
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

static class FaceExtension
{
  extension(Face face)
  {
    /// <summary>
    /// Rotate will rotate a face one step clockwise.
    /// </summary>
    public Face Rotate()
    {
      if (face == Face.FACE_NONE)
      {
        return face;
      }
      else
      {
        return face == Face.FACE_NORTHWEST ? Face.FACE_NORTH : face + 1;
      }
    }
  }
}

/// <summary>
/// RampComponent defines the logical section of the ramp.
/// 
/// A ramp is defined by a continuous, counterclockwise (i.e. NW, N, NE) contour
/// lying on the higher terrace of a terrace boundary. Note that we are still
/// thinking in non-inverted-Y coordinates here -- as drawn in Godot, this
/// contour will appear clockwise on screen.
/// </summary>
public enum RampComponent
{
  COMPONENT_NONE,
  COMPONENT_HEAD,
  COMPONENT_BODY,
  COMPONENT_TAIL,
}

public record Ramp
{
  /// <summary>
  /// Rotate rotates a ramp struct clockwise by <c>pi / 4</c>.
  /// </summary>
  /// <returns></returns>
  internal Ramp Rotate()
  {
    return this with
    {
      Face = this.Face.Rotate().Rotate(),
      components = this.components.Select(x => x.Rotate()).ToList(),
    };
  }

  public Face Face;
  internal List<Component> components = [];
  public Component Head
  {
    get
    {
      return components.First(x => x.RampComponent == RampComponent.COMPONENT_HEAD);
    }
  }
  public Component Body
  {
    get
    {
      return components.First(x => x.RampComponent == RampComponent.COMPONENT_BODY);
    }
  }
  public Component Tail
  {
    get
    {
      return components.First(x => x.RampComponent == RampComponent.COMPONENT_TAIL);
    }
  }

  public (Model.ContourInfo, List<Model.TerrainInfo>) Diff(
    Model.Terrain terrain,
    Model.ContourInfo c)
  {
    Dictionary<Vector2I, Model.TerrainInfo> diff = [];
    int? head = null;
    int? tail = null;

    for (int i = 0; i < c.Segment.Count; i++)
    {
      Model.TerrainInfo ti = terrain.Get(c.Segment[i]);
      if (head == null)
      {
        if (this.Head.Match(terrain, ti))
        {
          head = i;
        }
        continue;
      }

      if (this.Tail.Match(terrain, ti))
      {
        tail = i;
        continue;
      }

      // All cells between head and tail must conform to a specific structure.
      if (this.Body.Match(terrain, ti))
      {
        continue;
      }

      // Contour no longer matches body or tail. No valid end to the current
      // head.
      if (tail != null)
      {
        break;
      }

      head = null;
    }

    if (head == null || tail == null)
    {
      return (c with { Segment = [] }, []);
    }

    foreach (Model.TerrainInfo ti in this.Head.Diff(
      terrain,
      terrain.Get(c.Segment[head.Value])))
    {
      if (
        !diff.ContainsKey(ti.Position) ||
        !diff[ti.Position].Flags.HasFlag(Model.TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED))
      {
        diff[ti.Position] = ti;
      }
    }

    for (int i = head!.Value + 1; i < tail.Value; i++)
    {
      foreach (Model.TerrainInfo ti in this.Body.Diff(
        terrain,
        terrain.Get(c.Segment[i])))
      {
        if (
          !diff.ContainsKey(ti.Position) ||
          !diff[ti.Position].Flags.HasFlag(Model.TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED))
        {
          diff[ti.Position] = ti;
        }
      }
    }

    foreach (Model.TerrainInfo ti in this.Tail.Diff(
      terrain,
      terrain.Get(c.Segment[tail.Value])))
    {
      if (
        !diff.ContainsKey(ti.Position) ||
        !diff[ti.Position].Flags.HasFlag(Model.TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED))
      {
        diff[ti.Position] = ti;
      }
    }

    List<Vector2I> segment = c.Segment.Slice(
      head.Value,
      tail.Value - head.Value + 1);

    diff[segment[0]] = diff[segment[0]] with
    {
      Ramp = new()
      {
        Face = this.Face,
        Component = RampComponent.COMPONENT_HEAD,
      },
    };

    for (int i = 1; i < segment.Count - 1; i++)
    {
      diff[segment[i]] = diff[segment[i]] with
      {
        Ramp = new()
        {
          Face = this.Face,
          Component = RampComponent.COMPONENT_BODY,
        },
      };
    }

    diff[segment[^1]] = diff[segment[^1]] with
    {
      Ramp = new()
      {
        Face = this.Face,
        Component = RampComponent.COMPONENT_TAIL,
      },
    };

    return (c with
    {
      Segment = segment,
    }, diff.Values.ToList());
  }

  public bool Match(Model.Terrain terrain, Model.TerrainInfo ti)
  {
    return new List<Component>() {
      this.Head,
      this.Body,
      this.Tail,
    }.Any(x => x.Match(terrain, ti));
  }
}

internal static class ArrayUtils
{
  /// <summary>
  /// Rotate will rotate a 2D array counterclockwise.
  /// </summary>
  internal static T[,] Rotate<T>(T[,] data)
  {
    int xs = data.GetLength(0);
    int ys = data.GetLength(1);

    T[,] result = new T[ys, xs];
    for (int i = 0; i < xs; i++)
    {
      for (int j = 0; j < ys; j++)
      {
        result[ys - 1 - j, i] = data[i, j];
      }
    }

    return result;
  }

  /// <summary>
  /// Reflect will flip a 2D array around the y-axis. To flip by the x-axis,
  /// use <c>ArrayUtils.Rotate(ArrayUtils.Rotate(ArrayUtils.Reflect(data)))</c>.
  /// </summary>
  internal static T[,] Reflect<T>(T[,] data)
  {
    int xs = data.GetLength(0);
    int ys = data.GetLength(1);

    T[,] result = new T[xs, ys];

    for (int i = 0; i < xs; i++)
    {
      for (int j = 0; j < ys; j++)
      {
        result[i, ys - 1 - j] = data[i, j];
      }
    }

    return result;
  }
}

public record Component
{
  internal Component Rotate()
  {
    return this with
    {
      Mask = ArrayUtils.Rotate(this.Mask),
      Terrace = ArrayUtils.Rotate(this.Terrace),
      Offset = ArrayUtils.Rotate(this.Offset),
      Flags = ArrayUtils.Rotate(this.Flags),
    };
  }

  internal Component Reflect()
  {
    return this with
    {
      Mask = ArrayUtils.Reflect(this.Mask),
      Terrace = ArrayUtils.Reflect(this.Terrace),
      Offset = ArrayUtils.Reflect(this.Offset),
      Flags = ArrayUtils.Reflect(this.Flags),
    };
  }

  [Flags]
  internal enum M
  {
    MASK_NONE = 0,
    MASK_SOURCE = 1 << 1,
    MASK_TARGET = 1 << 2,

    MASK_ROOT = 1 << 3,

    MASK_IGNORE = MASK_SOURCE | MASK_TARGET,
  }

  internal Vector2I Root
  {
    get
    {
      for (int i = 0; i < this.Mask.GetLength(0); i++)
      {
        for (int j = 0; j < this.Mask.GetLength(1); j++)
        {
          if (this.Mask[i, j].HasFlag(Component.M.MASK_ROOT))
          {
            return new Vector2I(i, j);
          }
        }
      }
      return new();
    }
  }

  internal RampComponent RampComponent;

  internal M[,] Mask = new M[0, 0];
  internal M[,] Terrace = new M[0, 0];
  internal int[,] Offset = new int[0, 0];
  internal Model.TerrainInfo.Flag[,] Flags = new Model.TerrainInfo.Flag[0, 0];

  /// <summary>
  /// Diff returns the set of mutations necessary to implement a ramp component
  /// at the given tile in the terrain.
  /// </summary>
  public List<Model.TerrainInfo> Diff(
    Model.Terrain terrain,
    Model.TerrainInfo ti)
  {
    List<Model.TerrainInfo> diff = [];
    for (int i = 0; i < this.Mask.GetLength(0); i++)
    {
      for (int j = 0; j < this.Mask.GetLength(1); j++)
      {
        Vector2I p = ti.Position + new Vector2I(i, j) - this.Root;
        if (p.X < 0 || p.Y < 0 || p.X >= terrain.D.X || p.Y >= terrain.D.Y)
        {
          continue;
        }

        Model.TerrainInfo n = terrain.Get(p);

        diff.Add(n with
        {
          Terrace = this.Terrace[i, j].HasFlag(Component.M.MASK_SOURCE) ? ti.Terrace : ti.Terrace - 1,
          Offset = this.Offset[i, j],
          // Overwrite the cliff edge flag.
          Flags =
           (n.Flags & ~Model.TerrainInfo.Flag.FLAG_IS_CLIFF_EDGE) |
           (this.Flags[i, j] & (
            Model.TerrainInfo.Flag.FLAG_IS_CLIFF_EDGE |
            Model.TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED |
            Model.TerrainInfo.Flag.FLAG_IS_CLIFF_EDGE_LOCKED)),
        });
      }
    }
    return diff;
  }

  /// <summary>
  /// Match checks if the current ramp component may fit around the given
  /// terrain tile.
  /// </summary>
  public bool Match(
    Model.Terrain terrain,
    Model.TerrainInfo ti)
  {
    Godot.Vector2I min = ti.Position - this.Root;
    Godot.Vector2I max = ti.Position - this.Root + new Godot.Vector2I(this.Mask.GetLength(0) - 1, this.Mask.GetLength(1) - 1);

    // The template must at least fit within the subgrid.
    if (min.X < 0 || min.Y < 0 || max.X >= terrain.D.X || max.Y >= terrain.D.Y)
    {
      return false;
    }

    for (int i = 0; i < this.Mask.GetLength(0); i++)
    {
      for (int j = 0; j < this.Mask.GetLength(1); j++)
      {
        Godot.Vector2I offset = new Godot.Vector2I(i, j) - this.Root;
        Godot.Vector2I p = ti.Position + offset;

        // Match only if the cell is not part of a ramp already.
        if (terrain.Get(p).Flags.HasFlag(Model.TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED))
        {
          return false;
        }

        Component.M a = this.Mask[i, j];

        if (a.HasFlag(Component.M.MASK_IGNORE))
        {
          continue;
        }

        if (a.HasFlag(Component.M.MASK_SOURCE) && ti.Terrace == terrain.Get(p).Terrace)
        {
          continue;
        }
        if (a.HasFlag(Component.M.MASK_TARGET) && ti.Terrace == terrain.Get(p).Terrace + 1)
        {
          continue;
        }

        return false;
      }
    }
    return true;
  }
}

public static class Registry
{
  private static Component component_north_tail = new Component
  {
    RampComponent = RampComponent.COMPONENT_TAIL,
    Mask = new Component.M[4, 6] {
      { Component.M.MASK_SOURCE, Component.M.MASK_SOURCE, Component.M.MASK_SOURCE,                         Component.M.MASK_TARGET, Component.M.MASK_TARGET, Component.M.MASK_TARGET },
      { Component.M.MASK_SOURCE, Component.M.MASK_SOURCE, Component.M.MASK_SOURCE | Component.M.MASK_ROOT, Component.M.MASK_TARGET, Component.M.MASK_TARGET, Component.M.MASK_TARGET },
      { Component.M.MASK_SOURCE, Component.M.MASK_SOURCE, Component.M.MASK_SOURCE,                         Component.M.MASK_TARGET, Component.M.MASK_TARGET, Component.M.MASK_TARGET },
      { Component.M.MASK_SOURCE, Component.M.MASK_SOURCE, Component.M.MASK_SOURCE,                         Component.M.MASK_TARGET, Component.M.MASK_TARGET, Component.M.MASK_TARGET },
    },
    Terrace = new Component.M[4, 6] {
      { Component.M.MASK_SOURCE, Component.M.MASK_SOURCE, Component.M.MASK_SOURCE,                         Component.M.MASK_TARGET, Component.M.MASK_TARGET, Component.M.MASK_TARGET },
      { Component.M.MASK_SOURCE, Component.M.MASK_SOURCE, Component.M.MASK_SOURCE,                         Component.M.MASK_TARGET, Component.M.MASK_TARGET, Component.M.MASK_TARGET },
      { Component.M.MASK_SOURCE, Component.M.MASK_SOURCE, Component.M.MASK_SOURCE,                         Component.M.MASK_TARGET, Component.M.MASK_TARGET, Component.M.MASK_TARGET },
      { Component.M.MASK_SOURCE, Component.M.MASK_SOURCE, Component.M.MASK_SOURCE,                         Component.M.MASK_TARGET, Component.M.MASK_TARGET, Component.M.MASK_TARGET },
    },
    Offset = new int[4, 6] {
      {  0, -1, -2,  2,  1,  0 },
      {  0, -1, -2,  2,  1,  0 },
      {  0,  0,  0,  0,  0,  0 },
      {  0,  0,  0,  0,  0,  0 },
    },
    Flags = new Model.TerrainInfo.Flag[4, 6] {
      {
        Model.TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED | Model.TerrainInfo.Flag.FLAG_IS_CLIFF_EDGE_LOCKED,
        Model.TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED | Model.TerrainInfo.Flag.FLAG_IS_CLIFF_EDGE_LOCKED,
        Model.TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED | Model.TerrainInfo.Flag.FLAG_IS_CLIFF_EDGE_LOCKED,
        Model.TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED | Model.TerrainInfo.Flag.FLAG_IS_CLIFF_EDGE_LOCKED,
        Model.TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED | Model.TerrainInfo.Flag.FLAG_IS_CLIFF_EDGE_LOCKED,
        Model.TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED | Model.TerrainInfo.Flag.FLAG_IS_CLIFF_EDGE_LOCKED,
      },
      {
        Model.TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED | Model.TerrainInfo.Flag.FLAG_IS_CLIFF_EDGE_LOCKED,
        Model.TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED | Model.TerrainInfo.Flag.FLAG_IS_CLIFF_EDGE_LOCKED,
        Model.TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED | Model.TerrainInfo.Flag.FLAG_IS_CLIFF_EDGE_LOCKED,
        Model.TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED | Model.TerrainInfo.Flag.FLAG_IS_CLIFF_EDGE_LOCKED,
        Model.TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED | Model.TerrainInfo.Flag.FLAG_IS_CLIFF_EDGE_LOCKED,
        Model.TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED | Model.TerrainInfo.Flag.FLAG_IS_CLIFF_EDGE_LOCKED,
      },
      {
        Model.TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED,
        Model.TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED,
        Model.TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED | Model.TerrainInfo.Flag.FLAG_IS_CLIFF_EDGE,
        Model.TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED | Model.TerrainInfo.Flag.FLAG_IS_CLIFF_EDGE,
        Model.TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED,
        Model.TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED,
      },
      {
        Model.TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED,
        Model.TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED,
        Model.TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED | Model.TerrainInfo.Flag.FLAG_IS_CLIFF_EDGE,
        Model.TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED | Model.TerrainInfo.Flag.FLAG_IS_CLIFF_EDGE,
        Model.TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED,
        Model.TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED,
      },
    },
  };
  private static Component component_northeast_tail = new Component
  {
    RampComponent = RampComponent.COMPONENT_TAIL,
    Mask = new Component.M[5, 7]
    {
      { Component.M.MASK_SOURCE, Component.M.MASK_SOURCE, Component.M.MASK_SOURCE, Component.M.MASK_SOURCE,                         Component.M.MASK_IGNORE, Component.M.MASK_IGNORE, Component.M.MASK_TARGET },
      { Component.M.MASK_SOURCE, Component.M.MASK_SOURCE, Component.M.MASK_SOURCE, Component.M.MASK_SOURCE,                         Component.M.MASK_IGNORE, Component.M.MASK_IGNORE, Component.M.MASK_TARGET },
      { Component.M.MASK_SOURCE, Component.M.MASK_SOURCE, Component.M.MASK_SOURCE, Component.M.MASK_SOURCE | Component.M.MASK_ROOT, Component.M.MASK_TARGET, Component.M.MASK_TARGET, Component.M.MASK_TARGET },
      { Component.M.MASK_SOURCE, Component.M.MASK_SOURCE, Component.M.MASK_SOURCE, Component.M.MASK_TARGET,                         Component.M.MASK_TARGET, Component.M.MASK_TARGET, Component.M.MASK_TARGET },
      { Component.M.MASK_SOURCE, Component.M.MASK_SOURCE, Component.M.MASK_TARGET, Component.M.MASK_TARGET,                         Component.M.MASK_TARGET, Component.M.MASK_TARGET, Component.M.MASK_TARGET },
    },
    Terrace = new Component.M[5, 7]
    {
      { Component.M.MASK_SOURCE, Component.M.MASK_SOURCE, Component.M.MASK_SOURCE, Component.M.MASK_SOURCE,                         Component.M.MASK_SOURCE, Component.M.MASK_SOURCE, Component.M.MASK_TARGET },
      { Component.M.MASK_SOURCE, Component.M.MASK_SOURCE, Component.M.MASK_SOURCE, Component.M.MASK_SOURCE,                         Component.M.MASK_SOURCE, Component.M.MASK_TARGET, Component.M.MASK_TARGET },
      { Component.M.MASK_SOURCE, Component.M.MASK_SOURCE, Component.M.MASK_SOURCE, Component.M.MASK_SOURCE,                         Component.M.MASK_TARGET, Component.M.MASK_TARGET, Component.M.MASK_TARGET },
      { Component.M.MASK_SOURCE, Component.M.MASK_SOURCE, Component.M.MASK_SOURCE, Component.M.MASK_TARGET,                         Component.M.MASK_TARGET, Component.M.MASK_TARGET, Component.M.MASK_TARGET },
      { Component.M.MASK_SOURCE, Component.M.MASK_SOURCE, Component.M.MASK_TARGET, Component.M.MASK_TARGET,                         Component.M.MASK_TARGET, Component.M.MASK_TARGET, Component.M.MASK_TARGET },
    },
    Offset = new int[5, 7] {
      {  0,  0,  0, -1, -2,  2,  1 },
      {  0,  0, -1, -2,  2,  1,  0 },
      {  0,  0,  0,  0,  0,  0,  0 },
      {  0,  0,  0,  0,  0,  0,  0 },
      {  0,  0,  0,  0,  0,  0,  0 },
    },
    Flags = new Model.TerrainInfo.Flag[5, 7] {
      {
        Model.TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED | Model.TerrainInfo.Flag.FLAG_IS_CLIFF_EDGE_LOCKED,
        Model.TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED | Model.TerrainInfo.Flag.FLAG_IS_CLIFF_EDGE_LOCKED,
        Model.TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED | Model.TerrainInfo.Flag.FLAG_IS_CLIFF_EDGE_LOCKED,
        Model.TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED | Model.TerrainInfo.Flag.FLAG_IS_CLIFF_EDGE_LOCKED,
        Model.TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED | Model.TerrainInfo.Flag.FLAG_IS_CLIFF_EDGE_LOCKED,
        Model.TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED | Model.TerrainInfo.Flag.FLAG_IS_CLIFF_EDGE_LOCKED,
        Model.TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED | Model.TerrainInfo.Flag.FLAG_IS_CLIFF_EDGE_LOCKED,
      },
      {
        Model.TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED | Model.TerrainInfo.Flag.FLAG_IS_CLIFF_EDGE_LOCKED,
        Model.TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED | Model.TerrainInfo.Flag.FLAG_IS_CLIFF_EDGE_LOCKED,
        Model.TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED | Model.TerrainInfo.Flag.FLAG_IS_CLIFF_EDGE_LOCKED,
        Model.TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED | Model.TerrainInfo.Flag.FLAG_IS_CLIFF_EDGE_LOCKED,
        Model.TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED | Model.TerrainInfo.Flag.FLAG_IS_CLIFF_EDGE_LOCKED,
        Model.TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED | Model.TerrainInfo.Flag.FLAG_IS_CLIFF_EDGE_LOCKED,
        Model.TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED | Model.TerrainInfo.Flag.FLAG_IS_CLIFF_EDGE_LOCKED,
      },
      {
        Model.TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED,
        Model.TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED | Model.TerrainInfo.Flag.FLAG_IS_CLIFF_EDGE,
        Model.TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED | Model.TerrainInfo.Flag.FLAG_IS_CLIFF_EDGE,
        Model.TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED | Model.TerrainInfo.Flag.FLAG_IS_CLIFF_EDGE,
        Model.TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED | Model.TerrainInfo.Flag.FLAG_IS_CLIFF_EDGE_LOCKED,
        Model.TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED | Model.TerrainInfo.Flag.FLAG_IS_CLIFF_EDGE_LOCKED,
        Model.TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED,
      },
      {
        Model.TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED,
        Model.TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED | Model.TerrainInfo.Flag.FLAG_IS_CLIFF_EDGE,
        Model.TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED | Model.TerrainInfo.Flag.FLAG_IS_CLIFF_EDGE,
        Model.TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED | Model.TerrainInfo.Flag.FLAG_IS_CLIFF_EDGE,
        Model.TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED,
        Model.TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED,
        Model.TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED,
      },
      {
        Model.TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED,
        Model.TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED | Model.TerrainInfo.Flag.FLAG_IS_CLIFF_EDGE,
        Model.TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED | Model.TerrainInfo.Flag.FLAG_IS_CLIFF_EDGE,
        Model.TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED | Model.TerrainInfo.Flag.FLAG_IS_CLIFF_EDGE,
        Model.TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED,
        Model.TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED,
        Model.TerrainInfo.Flag.FLAG_IS_HEIGHT_LOCKED,
      },
    },
  };
  private static Ramp ramp_northeast = new Ramp()
  {
    Face = Face.FACE_NORTHEAST,
    components = [
      Registry.component_northeast_tail,
      new Component {
        RampComponent = RampComponent.COMPONENT_BODY,
        Mask = new Component.M[4, 5]{
          { Component.M.MASK_IGNORE, Component.M.MASK_IGNORE, Component.M.MASK_IGNORE, Component.M.MASK_IGNORE,                         Component.M.MASK_IGNORE },
          { Component.M.MASK_IGNORE, Component.M.MASK_IGNORE, Component.M.MASK_IGNORE, Component.M.MASK_IGNORE,                         Component.M.MASK_IGNORE },
          { Component.M.MASK_IGNORE, Component.M.MASK_IGNORE, Component.M.MASK_IGNORE, Component.M.MASK_IGNORE | Component.M.MASK_ROOT, Component.M.MASK_IGNORE },
          { Component.M.MASK_IGNORE, Component.M.MASK_IGNORE, Component.M.MASK_IGNORE, Component.M.MASK_IGNORE,                         Component.M.MASK_IGNORE },
        },
        Terrace = new Component.M[4, 5]{
          { Component.M.MASK_SOURCE, Component.M.MASK_SOURCE, Component.M.MASK_SOURCE, Component.M.MASK_SOURCE,                         Component.M.MASK_SOURCE },
          { Component.M.MASK_SOURCE, Component.M.MASK_SOURCE, Component.M.MASK_SOURCE, Component.M.MASK_SOURCE,                         Component.M.MASK_SOURCE },
          { Component.M.MASK_SOURCE, Component.M.MASK_SOURCE, Component.M.MASK_SOURCE, Component.M.MASK_SOURCE | Component.M.MASK_ROOT, Component.M.MASK_TARGET },
          { Component.M.MASK_SOURCE, Component.M.MASK_SOURCE, Component.M.MASK_SOURCE, Component.M.MASK_IGNORE,                         Component.M.MASK_TARGET },
        },
        Offset = new int[4, 5] {
          {  0,  0,  0,  0,  0 },
          {  0,  0,  0,  0,  0 },
          {  0,  0, -2, -1,  2 },
          {  0,  0,  0,  0,  0 },
        },
        Flags = new Model.TerrainInfo.Flag[4, 5] {
          {
            Model.TerrainInfo.Flag.FLAG_NONE,
            Model.TerrainInfo.Flag.FLAG_NONE,
            Model.TerrainInfo.Flag.FLAG_NONE,
            Model.TerrainInfo.Flag.FLAG_NONE,
            Model.TerrainInfo.Flag.FLAG_NONE,
          },
          {
            Model.TerrainInfo.Flag.FLAG_NONE,
            Model.TerrainInfo.Flag.FLAG_NONE,
            Model.TerrainInfo.Flag.FLAG_NONE,
            Model.TerrainInfo.Flag.FLAG_NONE,
            Model.TerrainInfo.Flag.FLAG_NONE,
          },
          {
            Model.TerrainInfo.Flag.FLAG_IS_CLIFF_EDGE_LOCKED,
            Model.TerrainInfo.Flag.FLAG_IS_CLIFF_EDGE_LOCKED,
            Model.TerrainInfo.Flag.FLAG_IS_CLIFF_EDGE_LOCKED,
            Model.TerrainInfo.Flag.FLAG_IS_CLIFF_EDGE_LOCKED,
            Model.TerrainInfo.Flag.FLAG_IS_CLIFF_EDGE_LOCKED,
          },
          {
            Model.TerrainInfo.Flag.FLAG_NONE,
            Model.TerrainInfo.Flag.FLAG_NONE,
            Model.TerrainInfo.Flag.FLAG_NONE,
            Model.TerrainInfo.Flag.FLAG_NONE,
            Model.TerrainInfo.Flag.FLAG_NONE,
          },
        },
      },
      Registry.component_northeast_tail.Reflect().Rotate() with {
        RampComponent = RampComponent.COMPONENT_HEAD,
      }

    ],
  };

  private static Ramp ramp_north = new Ramp()
  {
    Face = Face.FACE_NORTH,
    components = [
      component_north_tail,
      new Component {
        RampComponent = RampComponent.COMPONENT_BODY,
        Mask = new Component.M[1, 6] {
          { Component.M.MASK_SOURCE, Component.M.MASK_SOURCE, Component.M.MASK_SOURCE | Component.M.MASK_ROOT, Component.M.MASK_TARGET, Component.M.MASK_TARGET, Component.M.MASK_TARGET },
        },
        Terrace = new Component.M[1, 6] {
          { Component.M.MASK_SOURCE, Component.M.MASK_SOURCE, Component.M.MASK_SOURCE,                         Component.M.MASK_TARGET, Component.M.MASK_TARGET, Component.M.MASK_TARGET },
        },
        Offset = new int[1, 6] {
          {  0, -1, -2,  2,  1,  0 },
        },
        Flags = new Model.TerrainInfo.Flag[1, 6] {
          { Model.TerrainInfo.Flag.FLAG_IS_CLIFF_EDGE_LOCKED, Model.TerrainInfo.Flag.FLAG_IS_CLIFF_EDGE_LOCKED, Model.TerrainInfo.Flag.FLAG_IS_CLIFF_EDGE_LOCKED, Model.TerrainInfo.Flag.FLAG_IS_CLIFF_EDGE_LOCKED, Model.TerrainInfo.Flag.FLAG_IS_CLIFF_EDGE_LOCKED, Model.TerrainInfo.Flag.FLAG_IS_CLIFF_EDGE_LOCKED },
        },
      },
      component_north_tail.Reflect().Rotate().Rotate() with {
        RampComponent = RampComponent.COMPONENT_HEAD,
      },
    ],
  };

  internal static readonly List<Ramp> templates = [
    ramp_north,
    ramp_north.Rotate(),
    ramp_north.Rotate().Rotate(),
    ramp_north.Rotate().Rotate().Rotate(),

    ramp_northeast,
    ramp_northeast.Rotate(),
    ramp_northeast.Rotate().Rotate(),
    ramp_northeast.Rotate().Rotate().Rotate(),
  ];

  public static List<Face> SupportedFaces()
  {
    return Registry.templates.Select(x => x.Face).Distinct().ToList();
  }

  public static (Model.ContourInfo, List<Model.TerrainInfo>) Diff(
    Model.Terrain terrain,
    Model.ContourInfo c)
  {
    return Registry.templates.First(x => x.Face == c.Face).Diff(terrain, c);
  }

  public static List<Face> Match(
    Model.Terrain terrain,
    Model.TerrainInfo ti)
  {
    List<Face> valid = new();
    foreach (Ramp t in Registry.templates)
    {
      if (t.Match(terrain, ti))
      {
        valid.Add(t.Face);
      }
    }

    return valid;
  }
}