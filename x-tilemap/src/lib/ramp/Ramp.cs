using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace DF.X.TileMap.Lib.Ramp;

public enum Face
{
  FACE_NONE = 0,
  FACE_NORTH = 1 << 1,
  FACE_NORTHEAST = 1 << 2,
  FACE_SOUTH = 1 << 3,
}

public record Ramp
{
  public Face Face;
  public Component Head = new();
  public Component Body = new();
  public Component Tail = new();

  public (Model.ContourInfo, List<Model.TerrainInfo>) Diff(Model.Terrain terrain, Model.ContourInfo c)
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
      }
      else
      {
        if (!this.Tail.Match(terrain, ti))
        {
          if (this.Body.Match(terrain, ti))
          {
            continue;
          }
          else
          {
            head = null;
            continue;
          }
        }
        else
        {
          tail = i;
        }
      }
    }

    if (head == null || tail == null)
    {
      return (c with { Segment = [] }, []);
    }

    GD.Print("DEBUG(Ramp.cs): Diff head = ", head, ", tail = ", tail);

    foreach (Model.TerrainInfo ti in this.Head.Diff(terrain, terrain.Get(c.Segment[head.Value])))
    {
      if (!diff.ContainsKey(ti.Position) || !diff[ti.Position].IsImmutable)
      {
        diff[ti.Position] = ti;
      }
    }

    for (int i = head!.Value + 1; i < tail.Value; i++)
    {
      foreach (Model.TerrainInfo ti in this.Body.Diff(terrain, terrain.Get(c.Segment[i])))
      {
        if (!diff.ContainsKey(ti.Position) || !diff[ti.Position].IsImmutable)
        {
          diff[ti.Position] = ti;
        }
      }
    }

    foreach (Model.TerrainInfo ti in this.Tail.Diff(terrain, terrain.Get(c.Segment[tail.Value])))
    {
      if (!diff.ContainsKey(ti.Position) || !diff[ti.Position].IsImmutable)
      {
        diff[ti.Position] = ti;
      }
    }

    return (c with
    {
      Segment = c.Segment.Slice(head.Value, tail.Value - head.Value + 1),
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

public record Component
{
  [Flags]
  internal enum M
  {
    MASK_NONE = 0,
    MASK_SOURCE = 1 << 1,
    MASK_TARGET = 1 << 2,

    MASK_ROOT = 1 << 3,

    MASK_EITHER = MASK_SOURCE | MASK_TARGET,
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

  internal M[,] Mask = new M[0, 0];
  internal M[,] Terrace = new M[0, 0];
  internal int[,] Offset = new int[0, 0];
  internal bool[,] IsImmutable = new bool[0, 0];
  internal bool[,] IsCliffEdge = new bool[0, 0];

  public List<Model.TerrainInfo> Diff(Model.Terrain terrain, Model.TerrainInfo ti)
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
          IsImmutable = n.IsImmutable || this.IsImmutable[i, j],
          IsRamp = true,
          IsCliffEdge = this.IsCliffEdge[i, j],
        });
      }
    }
    return diff;
  }

  public bool Match(Model.Terrain terrain, Model.TerrainInfo ti)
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

        Component.M a = this.Mask[i, j];

        // Match only if the cell is not part of a ramp already.
        if (a.HasFlag(Component.M.MASK_SOURCE) && ti.Terrace == terrain.Get(p).Terrace && !terrain.Get(p).IsRamp)
        {
          continue;
        }
        if (a.HasFlag(Component.M.MASK_TARGET) && ti.Terrace == terrain.Get(p).Terrace + 1 && !terrain.Get(p).IsRamp)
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
  static readonly List<Ramp> templates = [
    new Ramp() {
      Face = Face.FACE_SOUTH,
        Head = new Component {
          Mask = new Component.M[7, 6] {
            { Component.M.MASK_SOURCE, Component.M.MASK_EITHER, Component.M.MASK_EITHER, Component.M.MASK_TARGET, Component.M.MASK_TARGET, Component.M.MASK_TARGET },
            { Component.M.MASK_SOURCE, Component.M.MASK_EITHER, Component.M.MASK_EITHER, Component.M.MASK_TARGET, Component.M.MASK_TARGET, Component.M.MASK_TARGET },
            { Component.M.MASK_SOURCE, Component.M.MASK_EITHER, Component.M.MASK_EITHER, Component.M.MASK_TARGET, Component.M.MASK_TARGET, Component.M.MASK_TARGET },
            { Component.M.MASK_SOURCE, Component.M.MASK_EITHER, Component.M.MASK_EITHER, Component.M.MASK_TARGET, Component.M.MASK_TARGET, Component.M.MASK_TARGET },
            { Component.M.MASK_SOURCE | Component.M.MASK_ROOT, Component.M.MASK_TARGET, Component.M.MASK_TARGET, Component.M.MASK_TARGET, Component.M.MASK_TARGET, Component.M.MASK_TARGET },
            { Component.M.MASK_SOURCE, Component.M.MASK_TARGET, Component.M.MASK_TARGET, Component.M.MASK_TARGET, Component.M.MASK_TARGET, Component.M.MASK_TARGET },
            { Component.M.MASK_SOURCE, Component.M.MASK_TARGET, Component.M.MASK_TARGET, Component.M.MASK_TARGET, Component.M.MASK_TARGET, Component.M.MASK_TARGET },
          },
          Terrace = new Component.M[7, 6] {
            { Component.M.MASK_SOURCE, Component.M.MASK_SOURCE, Component.M.MASK_SOURCE, Component.M.MASK_TARGET, Component.M.MASK_TARGET, Component.M.MASK_TARGET },
            { Component.M.MASK_SOURCE, Component.M.MASK_SOURCE, Component.M.MASK_SOURCE, Component.M.MASK_TARGET, Component.M.MASK_TARGET, Component.M.MASK_TARGET },
            { Component.M.MASK_SOURCE, Component.M.MASK_SOURCE, Component.M.MASK_SOURCE, Component.M.MASK_TARGET, Component.M.MASK_TARGET, Component.M.MASK_TARGET },
            { Component.M.MASK_SOURCE, Component.M.MASK_SOURCE, Component.M.MASK_SOURCE, Component.M.MASK_TARGET, Component.M.MASK_TARGET, Component.M.MASK_TARGET },
            { Component.M.MASK_SOURCE, Component.M.MASK_SOURCE, Component.M.MASK_SOURCE, Component.M.MASK_TARGET, Component.M.MASK_TARGET, Component.M.MASK_TARGET },
            { Component.M.MASK_SOURCE, Component.M.MASK_TARGET, Component.M.MASK_TARGET, Component.M.MASK_TARGET, Component.M.MASK_TARGET, Component.M.MASK_TARGET },
            { Component.M.MASK_SOURCE, Component.M.MASK_TARGET, Component.M.MASK_TARGET, Component.M.MASK_TARGET, Component.M.MASK_TARGET, Component.M.MASK_TARGET },
          },
          Offset = new int[7, 6] {
            { 0, -1, -2, 2, 1, 0 },
            { 0, -1, -2, 2, 1, 0 },
            { 0, -1, -2, 2, 1, 0 },
            { 0, -1, -2, 2, 1, 0 },
            { 0, -1, -2, 2, 1, 0 },
            { 0, 0, 0, 0, 0, 0 },
            { 0, 0, 0, 0, 0, 0 },
          },
          IsImmutable = new bool[7, 6] {
            { true, false, false, false, false, true },
            { true, false, false, false, false, true },
            { true, false, false, false, false, true },
            { true, true, true, true, true, true },
            { true, true, true, true, true, true },
            { true, true, true, true, true, true },
            { true, false, false, false, false, true },
          },
          IsCliffEdge = new bool[7, 6] {
            { false, false, false, false, false, false },
            { false, false, false, false, false, false },
            { false, false, false, false, false, false },
            { false, false, false, false, false, false },
            { true, true, true, true, true, false },
            { true, true, false, false, false, false },
            { true, false, false, false, false, false },
          },
        },
        Body = new Component {
          Mask = new Component.M[1, 6] {
            { Component.M.MASK_SOURCE | Component.M.MASK_ROOT, Component.M.MASK_EITHER, Component.M.MASK_EITHER, Component.M.MASK_TARGET, Component.M.MASK_TARGET, Component.M.MASK_TARGET },
          },
          Terrace = new Component.M[1, 6] {

            { Component.M.MASK_SOURCE, Component.M.MASK_SOURCE, Component.M.MASK_SOURCE, Component.M.MASK_TARGET, Component.M.MASK_TARGET, Component.M.MASK_TARGET },
          },
          Offset = new int[1, 6] {
            { 0, -1, -2, 2, 1, 0 },
          },
          IsImmutable = new bool[1, 6] {
            { true, false, false, false, false, true },
          },
          IsCliffEdge = new bool[1, 6] {
            { false, false, false, false, false, false }
          },
        },
        Tail = new Component {
          Mask = new Component.M[7, 6] {
            // invert_y = True
            { Component.M.MASK_SOURCE, Component.M.MASK_TARGET, Component.M.MASK_TARGET, Component.M.MASK_TARGET, Component.M.MASK_TARGET, Component.M.MASK_TARGET },
            { Component.M.MASK_SOURCE, Component.M.MASK_TARGET, Component.M.MASK_TARGET, Component.M.MASK_TARGET, Component.M.MASK_TARGET, Component.M.MASK_TARGET },
            { Component.M.MASK_SOURCE | Component.M.MASK_ROOT, Component.M.MASK_TARGET, Component.M.MASK_TARGET, Component.M.MASK_TARGET, Component.M.MASK_TARGET, Component.M.MASK_TARGET },
            { Component.M.MASK_SOURCE, Component.M.MASK_EITHER, Component.M.MASK_EITHER, Component.M.MASK_TARGET, Component.M.MASK_TARGET, Component.M.MASK_TARGET },
            { Component.M.MASK_SOURCE, Component.M.MASK_EITHER, Component.M.MASK_EITHER, Component.M.MASK_TARGET, Component.M.MASK_TARGET, Component.M.MASK_TARGET },
            { Component.M.MASK_SOURCE, Component.M.MASK_EITHER, Component.M.MASK_EITHER, Component.M.MASK_TARGET, Component.M.MASK_TARGET, Component.M.MASK_TARGET },
            { Component.M.MASK_SOURCE, Component.M.MASK_EITHER, Component.M.MASK_EITHER, Component.M.MASK_TARGET, Component.M.MASK_TARGET, Component.M.MASK_TARGET },
          },
          Terrace = new Component.M[7, 6] {
            { Component.M.MASK_SOURCE, Component.M.MASK_TARGET, Component.M.MASK_TARGET, Component.M.MASK_TARGET, Component.M.MASK_TARGET, Component.M.MASK_TARGET },
            { Component.M.MASK_SOURCE, Component.M.MASK_TARGET, Component.M.MASK_TARGET, Component.M.MASK_TARGET, Component.M.MASK_TARGET, Component.M.MASK_TARGET },
            { Component.M.MASK_SOURCE, Component.M.MASK_SOURCE, Component.M.MASK_SOURCE, Component.M.MASK_TARGET, Component.M.MASK_TARGET, Component.M.MASK_TARGET },
            { Component.M.MASK_SOURCE, Component.M.MASK_SOURCE, Component.M.MASK_SOURCE, Component.M.MASK_TARGET, Component.M.MASK_TARGET, Component.M.MASK_TARGET },
            { Component.M.MASK_SOURCE, Component.M.MASK_SOURCE, Component.M.MASK_SOURCE, Component.M.MASK_TARGET, Component.M.MASK_TARGET, Component.M.MASK_TARGET },
            { Component.M.MASK_SOURCE, Component.M.MASK_SOURCE, Component.M.MASK_SOURCE, Component.M.MASK_TARGET, Component.M.MASK_TARGET, Component.M.MASK_TARGET },
            { Component.M.MASK_SOURCE, Component.M.MASK_SOURCE, Component.M.MASK_SOURCE, Component.M.MASK_TARGET, Component.M.MASK_TARGET, Component.M.MASK_TARGET },
          },
          Offset = new int[7, 6] {
            { 0, 0, 0, 0, 0, 0 },
            { 0, 0, 0, 0, 0, 0 },
            { 0, -1, -2, 2, 1, 0 },
            { 0, -1, -2, 2, 1, 0 },
            { 0, -1, -2, 2, 1, 0 },
            { 0, -1, -2, 2, 1, 0 },
            { 0, -1, -2, 2, 1, 0 },
          },
          IsImmutable = new bool[7, 6] {
            { true, false, false, false, false, true },
            { true, true, true, true, true, true },
            { true, true, true, true, true, true },
            { true, true, true, true, true, true },
            { true, false, false, false, false, true },
            { true, false, false, false, false, true },
            { true, false, false, false, false, true },
          },
          IsCliffEdge = new bool[7, 6] {
            { true, false, false, false, false, false },
            { true, true, false, false, false, false },
            { true, true, true, true, true, false },
            { false, false, false, false, false, false },
            { false, false, false, false, false, false },
            { false, false, false, false, false, false },
            { false, false, false, false, false, false },
          },
        },
    }
  ];

  public static (Model.ContourInfo, List<Model.TerrainInfo>) Diff(Model.Terrain terrain, Model.ContourInfo c)
  {
    Godot.GD.Print("DEBUG(Ramp.cs): Diff c = [",
      String.Join(
        ", ",
        c.Segment.Select(
          p => String.Format("({0}, {1})", p.X, p.Y))),
      "]");
    return Registry.templates.First(x => x.Face == c.Face).Diff(terrain, c);
  }

  public static List<Face> Match(Model.Terrain terrain, Model.TerrainInfo ti)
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