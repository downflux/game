using System;
using System.Collections.Generic;
using System.Linq;
using DF.X.TileMap.Model;
using Godot;

namespace DF.X.TileMap.Lib.Algorithms;

public static class LineDetector
{
  private static float DistanceToSegment(Godot.Vector2I a, Godot.Vector2I b, Godot.Vector2I p)
  {
    Godot.Vector2 q = Godot.Geometry2D.GetClosestPointToSegment(p, a, b);
    return ((Godot.Vector2)p).DistanceTo(q);

  }

  public static List<ContourInfo> Get(ContourInfo contour, bool debug = false)
  {
    return LineDetector.get(contour, debug);
  }

  private static List<ContourInfo> get(ContourInfo contour, bool debug)
  {
    if (contour.Segment.Count <= 2)
    {
      return [contour];
    }

    List<Godot.Vector2I> segment = contour.Segment.Select(x => x).ToList();
    if (segment[0] == segment[^1])
    {
      segment.RemoveAt(segment.Count - 1);
    }

    int m = 0;
    float d = 0;

    for (int i = 0; i < segment.Count; i++)
    {
      Vector2I p = segment[i];
      float e = LineDetector.DistanceToSegment(segment[0], segment[^1], p);
      if (e > d)
      {
        m = i;
        d = e;
      }
    }

    // TODO(minkezhang): Greatly expand tolerance for concave diagonals. The
    // generator should only give us contours with enough clearance to generate
    // the ramps.
    float tolerance = (float)(debug ? (10 * Math.Pow(segment[0].DistanceSquaredTo(segment[^1]), -0.25)) : 1.5f);
    if (d >= tolerance)
    {
      return LineDetector.get(
        contour with { Segment = segment.Slice(0, m + 1) },
        debug).Concat(
          LineDetector.get(
            contour with { Segment = segment.Slice(m + 1, segment.Count - m - 1) },
            debug)).ToList();
    }
    else
    {
      return [contour with { Segment = segment }];
    }
  }
}