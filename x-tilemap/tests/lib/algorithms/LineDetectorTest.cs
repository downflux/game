
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace DF.X.TileMap.Tests.Lib.Algorithms;

[TestSuite]
public class LineDetectorTest
{
  [TestCase]
  [RequireGodotRuntime]
  public void TestGet()
  {
    var configs = new (string name, Model.ContourInfo contour, List<Model.ContourInfo> want)[]
    {
      (
        "Simple",
        new Model.ContourInfo{
          Segment = new List<Vector2I>{ new Vector2I(0, 0), new Vector2I(0, 1)},
        },
        [
          new Model.ContourInfo{
            Segment = new List<Vector2I>{ new Vector2I(0, 0), new Vector2I(0, 1)},
          },
        ]
      ),
      (
        "Simple/Break",
        new Model.ContourInfo{
          Segment = new List<Vector2I>{ new Vector2I(0, 0), new Vector2I(10, 10), new Vector2I(10, 11)},
        },
        [
          new Model.ContourInfo{
            Segment = new List<Vector2I>{ new Vector2I(0, 0), new Vector2I(10, 10)},
          },
          new Model.ContourInfo{
            Segment = new List<Vector2I>{ new Vector2I(10, 11)},
          },
        ]
      ),
    };

    foreach (var tc in configs)
    {
      var got = DF.X.TileMap.Lib.Algorithms.LineDetector.Get(tc.contour);
      bool s = (got.Count == tc.want.Count) && got.Zip(tc.want, (g, w) => g.Segment.SequenceEqual(w.Segment)).All(m => m);
    }
  }
}