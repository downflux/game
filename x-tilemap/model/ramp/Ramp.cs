using System;
using System.Collections.Generic;
using System.Reflection;
using Godot;

namespace DF.X.TileMap.Model.Ramp;

[Flags]
public enum Direction
{
  RAMP_CANDIDATE_NONE = 0,
  RAMP_CANDIDATE_NORTH_NW = 1 << 1,
  RAMP_CANDIDATE_NORTH_NE = 1 << 2,
}

[Flags]
public enum Allowed
{
  ALLOWED_NONE = 0,
  ALLOWED_SOURCE = 1 << 1,
  ALLOWED_TARGET = 1 << 2,

  ALLOWED_EITHER = ALLOWED_SOURCE | ALLOWED_TARGET,
}

public static class Lookup
{
  private static Dictionary<Direction, Template> l = new()
  {
    {
      Direction.RAMP_CANDIDATE_NORTH_NW,
      new Template {
        Mask = new Allowed[5, 6]
        {
          { Allowed.ALLOWED_SOURCE, Allowed.ALLOWED_TARGET, Allowed.ALLOWED_TARGET, Allowed.ALLOWED_TARGET, Allowed.ALLOWED_TARGET, Allowed.ALLOWED_TARGET },
          { Allowed.ALLOWED_SOURCE, Allowed.ALLOWED_EITHER, Allowed.ALLOWED_EITHER, Allowed.ALLOWED_TARGET, Allowed.ALLOWED_TARGET, Allowed.ALLOWED_TARGET },
          { Allowed.ALLOWED_SOURCE, Allowed.ALLOWED_EITHER, Allowed.ALLOWED_EITHER, Allowed.ALLOWED_TARGET, Allowed.ALLOWED_TARGET, Allowed.ALLOWED_TARGET },
          { Allowed.ALLOWED_SOURCE, Allowed.ALLOWED_EITHER, Allowed.ALLOWED_EITHER, Allowed.ALLOWED_TARGET, Allowed.ALLOWED_TARGET, Allowed.ALLOWED_TARGET },
          { Allowed.ALLOWED_SOURCE, Allowed.ALLOWED_EITHER, Allowed.ALLOWED_EITHER, Allowed.ALLOWED_TARGET, Allowed.ALLOWED_TARGET, Allowed.ALLOWED_TARGET },
        },
        Offset = new Vector2I(0, 0),
        Ramp = Direction.RAMP_CANDIDATE_NORTH_NW,
      }
    },
    {
      Direction.RAMP_CANDIDATE_NORTH_NE,
      new Template {
        Mask = new Allowed[5, 6]
        {
          { Allowed.ALLOWED_SOURCE, Allowed.ALLOWED_EITHER, Allowed.ALLOWED_EITHER, Allowed.ALLOWED_TARGET, Allowed.ALLOWED_TARGET, Allowed.ALLOWED_TARGET },
          { Allowed.ALLOWED_SOURCE, Allowed.ALLOWED_EITHER, Allowed.ALLOWED_EITHER, Allowed.ALLOWED_TARGET, Allowed.ALLOWED_TARGET, Allowed.ALLOWED_TARGET },
          { Allowed.ALLOWED_SOURCE, Allowed.ALLOWED_EITHER, Allowed.ALLOWED_EITHER, Allowed.ALLOWED_TARGET, Allowed.ALLOWED_TARGET, Allowed.ALLOWED_TARGET },
          { Allowed.ALLOWED_SOURCE, Allowed.ALLOWED_EITHER, Allowed.ALLOWED_EITHER, Allowed.ALLOWED_TARGET, Allowed.ALLOWED_TARGET, Allowed.ALLOWED_TARGET },
          { Allowed.ALLOWED_SOURCE, Allowed.ALLOWED_TARGET, Allowed.ALLOWED_TARGET, Allowed.ALLOWED_TARGET, Allowed.ALLOWED_TARGET, Allowed.ALLOWED_TARGET },
        },
        Offset = new Vector2I(4, 0),
        Ramp = Direction.RAMP_CANDIDATE_NORTH_NE,
      }
    },
  };

  public static Direction Check(Model.Terrain terrain, TerrainInfo ti)
  {
    Direction valid = Direction.RAMP_CANDIDATE_NONE;
    foreach (KeyValuePair<Direction, Template> k in l)
    {
      if (k.Value.Match(terrain, ti))
      {
        valid |= k.Key;
      }
    }

    return valid;
  }
}

public class Template
{
  public Allowed[,] Mask { get; internal set; } = new Allowed[0, 0];
  public Vector2I Offset { get; internal set; }

  public Direction Ramp { get; internal set; }

  public bool Match(Model.Terrain terrain, TerrainInfo ti)
  {
    Vector2I min = ti.Position - this.Offset;
    Vector2I max = ti.Position - this.Offset + new Vector2I(this.Mask.GetLength(0) - 1, this.Mask.GetLength(1) - 1);

    // The template must at least fit within the subgrid.
    if (min.X < 0 || min.Y < 0 || max.X >= terrain.D.X || max.Y >= terrain.D.Y)
    {
      return false;
    }

    for (int i = 0; i < this.Mask.GetLength(0); i++)
    {
      for (int j = 0; j < this.Mask.GetLength(1); j++)
      {
        Vector2I offset = new Vector2I(i, j) - this.Offset;
        Vector2I p = ti.Position + offset;

        Allowed a = this.Mask[i, j];

        if (a.HasFlag(Allowed.ALLOWED_SOURCE) && ti.Terrace == terrain.Get(p).Terrace)
        {
          continue;
        }
        if (a.HasFlag(Allowed.ALLOWED_TARGET) && ti.Terrace == terrain.Get(p).Terrace + 1)
        {
          continue;
        }

        return false;
      }
    }
    return true;
  }
}