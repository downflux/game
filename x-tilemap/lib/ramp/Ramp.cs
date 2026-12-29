using System;
using System.Collections.Generic;

namespace DF.X.TileMap.Lib.Ramp;

/// <summary>
/// Direction represents the direction towards which the ramp opens.
/// </summary>
[Flags]
public enum Direction
{
  RAMP_CANDIDATE_NONE = 0,
  RAMP_CANDIDATE_NORTH_NW = 1 << 1,
  RAMP_CANDIDATE_NORTH_NE = 1 << 2,
  RAMP_CANDIDATE_SOUTH_SE = 1 << 3,
  RAMP_CANDIDATE_SOUTH_SW = 1 << 4,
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
      Direction.RAMP_CANDIDATE_SOUTH_SW,
      // Direction.RAMP_CANDIDATE_NORTH_NW,
      new Template {
        Mask = new Allowed[5, 6]
        {
          { Allowed.ALLOWED_SOURCE, Allowed.ALLOWED_TARGET, Allowed.ALLOWED_TARGET, Allowed.ALLOWED_TARGET, Allowed.ALLOWED_TARGET, Allowed.ALLOWED_TARGET },
          { Allowed.ALLOWED_SOURCE, Allowed.ALLOWED_EITHER, Allowed.ALLOWED_EITHER, Allowed.ALLOWED_TARGET, Allowed.ALLOWED_TARGET, Allowed.ALLOWED_TARGET },
          { Allowed.ALLOWED_SOURCE, Allowed.ALLOWED_EITHER, Allowed.ALLOWED_EITHER, Allowed.ALLOWED_TARGET, Allowed.ALLOWED_TARGET, Allowed.ALLOWED_TARGET },
          { Allowed.ALLOWED_SOURCE, Allowed.ALLOWED_EITHER, Allowed.ALLOWED_EITHER, Allowed.ALLOWED_TARGET, Allowed.ALLOWED_TARGET, Allowed.ALLOWED_TARGET },
          { Allowed.ALLOWED_SOURCE, Allowed.ALLOWED_EITHER, Allowed.ALLOWED_EITHER, Allowed.ALLOWED_TARGET, Allowed.ALLOWED_TARGET, Allowed.ALLOWED_TARGET },
        },
        Offset = new Godot.Vector2I(0, 0),
        Ramp = Direction.RAMP_CANDIDATE_SOUTH_SW,
        // Ramp = Direction.RAMP_CANDIDATE_NORTH_NW,
      }
    },
    {
      Direction.RAMP_CANDIDATE_SOUTH_SE,
      // Direction.RAMP_CANDIDATE_NORTH_NE,
      new Template {
        Mask = new Allowed[5, 6]
        {
          { Allowed.ALLOWED_SOURCE, Allowed.ALLOWED_EITHER, Allowed.ALLOWED_EITHER, Allowed.ALLOWED_TARGET, Allowed.ALLOWED_TARGET, Allowed.ALLOWED_TARGET },
          { Allowed.ALLOWED_SOURCE, Allowed.ALLOWED_EITHER, Allowed.ALLOWED_EITHER, Allowed.ALLOWED_TARGET, Allowed.ALLOWED_TARGET, Allowed.ALLOWED_TARGET },
          { Allowed.ALLOWED_SOURCE, Allowed.ALLOWED_EITHER, Allowed.ALLOWED_EITHER, Allowed.ALLOWED_TARGET, Allowed.ALLOWED_TARGET, Allowed.ALLOWED_TARGET },
          { Allowed.ALLOWED_SOURCE, Allowed.ALLOWED_EITHER, Allowed.ALLOWED_EITHER, Allowed.ALLOWED_TARGET, Allowed.ALLOWED_TARGET, Allowed.ALLOWED_TARGET },
          { Allowed.ALLOWED_SOURCE, Allowed.ALLOWED_TARGET, Allowed.ALLOWED_TARGET, Allowed.ALLOWED_TARGET, Allowed.ALLOWED_TARGET, Allowed.ALLOWED_TARGET },
        },
        Offset = new Godot.Vector2I(4, 0),
        Ramp = Direction.RAMP_CANDIDATE_SOUTH_SE,
        // Ramp = Direction.RAMP_CANDIDATE_NORTH_NE,
      }
    },
    {
      Direction.RAMP_CANDIDATE_NORTH_NE,
      // Direction.RAMP_CANDIDATE_SOUTH_SE,
      new Template {
        Mask = new Allowed[5, 6]
        {
          { Allowed.ALLOWED_TARGET, Allowed.ALLOWED_TARGET, Allowed.ALLOWED_TARGET, Allowed.ALLOWED_TARGET, Allowed.ALLOWED_TARGET, Allowed.ALLOWED_SOURCE },
          { Allowed.ALLOWED_TARGET, Allowed.ALLOWED_TARGET, Allowed.ALLOWED_TARGET, Allowed.ALLOWED_EITHER, Allowed.ALLOWED_EITHER, Allowed.ALLOWED_SOURCE },
          { Allowed.ALLOWED_TARGET, Allowed.ALLOWED_TARGET, Allowed.ALLOWED_TARGET, Allowed.ALLOWED_EITHER, Allowed.ALLOWED_EITHER, Allowed.ALLOWED_SOURCE },
          { Allowed.ALLOWED_TARGET, Allowed.ALLOWED_TARGET, Allowed.ALLOWED_TARGET, Allowed.ALLOWED_EITHER, Allowed.ALLOWED_EITHER, Allowed.ALLOWED_SOURCE },
          { Allowed.ALLOWED_TARGET, Allowed.ALLOWED_TARGET, Allowed.ALLOWED_TARGET, Allowed.ALLOWED_EITHER, Allowed.ALLOWED_EITHER, Allowed.ALLOWED_SOURCE },
        },
        Offset = new Godot.Vector2I(0, 5),
        Ramp = Direction.RAMP_CANDIDATE_NORTH_NE,
        // Ramp = Direction.RAMP_CANDIDATE_SOUTH_SE,
      }
    },
    {
      Direction.RAMP_CANDIDATE_NORTH_NW,
      // Direction.RAMP_CANDIDATE_SOUTH_SW,
      new Template {
        Mask = new Allowed[5, 6]
        {
          { Allowed.ALLOWED_TARGET, Allowed.ALLOWED_TARGET, Allowed.ALLOWED_TARGET, Allowed.ALLOWED_EITHER, Allowed.ALLOWED_EITHER, Allowed.ALLOWED_SOURCE },
          { Allowed.ALLOWED_TARGET, Allowed.ALLOWED_TARGET, Allowed.ALLOWED_TARGET, Allowed.ALLOWED_EITHER, Allowed.ALLOWED_EITHER, Allowed.ALLOWED_SOURCE },
          { Allowed.ALLOWED_TARGET, Allowed.ALLOWED_TARGET, Allowed.ALLOWED_TARGET, Allowed.ALLOWED_EITHER, Allowed.ALLOWED_EITHER, Allowed.ALLOWED_SOURCE },
          { Allowed.ALLOWED_TARGET, Allowed.ALLOWED_TARGET, Allowed.ALLOWED_TARGET, Allowed.ALLOWED_EITHER, Allowed.ALLOWED_EITHER, Allowed.ALLOWED_SOURCE },
          { Allowed.ALLOWED_TARGET, Allowed.ALLOWED_TARGET, Allowed.ALLOWED_TARGET, Allowed.ALLOWED_TARGET, Allowed.ALLOWED_TARGET, Allowed.ALLOWED_SOURCE },
        },
        Offset = new Godot.Vector2I(4, 5),
        Ramp = Direction.RAMP_CANDIDATE_NORTH_NW,
        // Ramp = Direction.RAMP_CANDIDATE_SOUTH_SW,
      }
    },
  };

  public static Direction Check(Model.Terrain terrain, Model.TerrainInfo ti)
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
  public Godot.Vector2I Offset { get; internal set; }

  public Direction Ramp { get; internal set; }

  public bool Match(Model.Terrain terrain, Model.TerrainInfo ti)
  {
    Godot.Vector2I min = ti.Position - this.Offset;
    Godot.Vector2I max = ti.Position - this.Offset + new Godot.Vector2I(this.Mask.GetLength(0) - 1, this.Mask.GetLength(1) - 1);

    // The template must at least fit within the subgrid.
    if (min.X < 0 || min.Y < 0 || max.X >= terrain.D.X || max.Y >= terrain.D.Y)
    {
      return false;
    }

    for (int i = 0; i < this.Mask.GetLength(0); i++)
    {
      for (int j = 0; j < this.Mask.GetLength(1); j++)
      {
        Godot.Vector2I offset = new Godot.Vector2I(i, j) - this.Offset;
        Godot.Vector2I p = ti.Position + offset;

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