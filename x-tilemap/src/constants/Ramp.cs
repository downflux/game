using System;

namespace DF.X.TileMap.Constants.Ramp;

/// <summary>
/// Face represents the direction towards which the ramp opens.
/// </summary>
[Flags]
public enum TmpFace
{
  FACE_NONE = 0,
  RAMP_NORTH_NW = 1 << 1,
  RAMP_NORTH_NE = 1 << 2,
  RAMP_SOUTH_SE = 1 << 3,
  RAMP_SOUTH_SW = 1 << 4,
}