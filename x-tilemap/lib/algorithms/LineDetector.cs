using System;
using System.Collections.Generic;
using System.Linq;
using DF.X.TileMap.Model;
using Godot;

namespace DF.X.TileMap.Lib.Algorithms;

public static class LineDetector
{
  public const float k_epsilon = 1.1f;
  private static float DistanceToSegment(Godot.Vector2I a, Godot.Vector2I b, Godot.Vector2I p)
  {
    Godot.Vector2 q = Godot.Geometry2D.GetClosestPointToSegment(p, a, b);
    return ((Godot.Vector2)p).DistanceTo(q);

  }

  public static List<ContourInfo> Get(ContourInfo contour, float epsilon = LineDetector.k_epsilon)
  {
    return LineDetector.RDP(contour, epsilon);
  }

  /// <summary>
  /// RDP sweeps through a line segment and breaks the segment into roughly
  /// linear adjacent segments. The input line segment is guaranteed to be a
  /// well-behaved contour -- that is, adjacent elements in the contour path
  /// are adjacent in the 2D space, and the contour is guaranteed to be
  /// non-looping.
  /// </summary>
  private static List<ContourInfo> RDP(ContourInfo contour, float epsilon)
  {
    if (contour.Segment.Count <= 2)
    {
      return [contour];
    }

    int m = 0;
    float d = 0;

    for (int i = 0; i < contour.Segment.Count; i++)
    {
      Vector2I p = contour.Segment[i];
      float e = LineDetector.DistanceToSegment(
        contour.Segment[0],
        contour.Segment[^1],
        p);
      if (e > d)
      {
        m = i;
        d = e;
      }
    }

    // The contour is a list of adjacent cells, not an arbitrary list of 2D
    // points. A cell is present once and only once in the list of contours
    // returned.
    if (d >= epsilon)
    {
      return LineDetector.RDP(
        contour with
        {
          Segment = contour.Segment.Slice(0, m + 1),
        },
        epsilon).Concat(
          LineDetector.RDP(
            contour with
            {
              Segment = contour.Segment.Slice(m + 1, contour.Segment.Count - m - 1),
            },
            epsilon)).ToList();
    }
    else
    {
      return [contour];
    }
  }
}