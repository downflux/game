using System;
using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using GdUnit4.Asserts;
using Godot;
using static GdUnit4.Assertions;

namespace DF.X.TileMap.Tests.Lib.Algorithms;

[TestSuite]
public class ContourTest
{
  private static bool[,] ToBool(int[,] data, List<Godot.Vector2I>? aux = null)
  {
    bool[,] result = new bool[data.GetLength(0), data.GetLength(1)];
    for (int i = 0; i < data.GetLength(0); i++)
    {
      for (int j = 0; j < data.GetLength(1); j++)
      {
        result[i, j] = data[i, j] > 0;
      }
    }

    aux ??= new();
    foreach (Vector2I p in aux)
    {
      result[p.X, p.Y] = true;
    }

    return result;
  }

  [TestCase]
  [RequireGodotRuntime]
  public void TestGet()
  {
    var configs = new (string name, int[,] data, List<Godot.Vector2I>? aux, List<List<Vector2I>> want)[]
    {
      (
        "Orphan",
        new int[3, 3]
        {
          { 0, 0, 0 },
          { 0, 1, 0 },
          { 0, 0, 0 },
        },
        null,
        [[new (1, 1)]]
      ),
      (
        "Line/Diagonal",
        new int[5, 5]
        {
          { 0, 0, 0, 0, 0 },
          { 0, 1, 0, 0, 0 },
          { 0, 0, 1, 0, 0 },
          { 0, 0, 0, 1, 0 },
          { 0, 0, 0, 0, 0 },
        },
        null,
        [[new (1, 1), new (2, 2), new (3, 3)]]
      ),
      (
        "Line/Odd",
        new int[3, 5]
        {
          { 0, 0, 0, 0, 0 },
          { 0, 1, 1, 1, 0 },
          { 0, 0, 0, 0, 0 },
        },
        null,
        [[new (1, 1), new (1, 2), new (1, 3)]]
      ),
      (
        "Line/Even",
        new int[3, 6]
        {
          { 0, 0, 0, 0, 0, 0 },
          { 0, 1, 1, 1, 1, 0 },
          { 0, 0, 0, 0, 0, 0 },
        },
        null,
        [[new (1, 1), new (1, 2), new (1, 3), new(1, 4)]]
      ),
      (
        // 0 0 0 0
        // 0 0 1 0
        // 0 s 0 0
        // 0 0 0 0
        "Diagonal/Pinch",
        new int[4, 4],
        [new (2, 1), new (1, 2)],
        [[new (1, 2), new (2, 1)]]
      ),
      (
        // 0 0 0 0
        // 0 s 1 0
        // 0 0 1 0
        // 0 0 0 0
        "Concave/L",
        new int[4, 4],
        [new (1, 1), new (2, 1), new (2, 2)],
        [[new (1, 1), new (2, 2), new (2, 1)]]
      ),
      (
        // 0 0 0 0
        // 0 1 1 0
        // 0 s 1 0
        // 0 0 0 0
        "Box/Small",
        new int[4, 4],
        [
          new (1, 1),
          new (1, 2),
          new (2, 2),
          new (2, 1),
        ],
        [[new (1, 1), new (1, 2), new (2, 2), new (2, 1)]]
      ),
      (
        // 0 0 0 0
        // 0 1 1 0
        // 0 1 1 0
        // 0 1 0 0
        // 0 0 0 0
        "Penninsula",
        new int[4, 5],
        [
          new (1, 1),
          new (1, 2),
          new (1, 3),
          new (2, 2),
          new (2, 3),
        ],
        [[new (1, 1), new (1, 2), new (1, 3), new (2, 3), new (2, 2)]]
      ),
      (
        // 0 0 0 0 0 0
        // 0 0 0 1 1 0
        // 0 0 0 1 1 0
        // 0 s 1 0 0 0
        // 0 1 1 0 0 0
        // 0 0 0 0 0 0
        "Pinch/Large",
        new int[6, 6],
        new List<Vector2I>{
          new (3, 1),
          new (4, 1),
          new (3, 2),
          new (4, 2),
          new (1, 3),
          new (2, 3),
          new (1, 4),
          new (2, 4),
        },
        [[
          new (1, 3), new (1, 4), new (2, 4), new (2, 3),  // Cross over
          new (3, 2), new (4, 2), new (4, 1), new (3, 1)]]
      ),
      (
        // 0 0 0 0 0 0 0
        // 1 0 0 0 0 0 0
        // 1 0 0 0 0 0 0
        // 0 1 0 0 1 1 0
        // 0 0 1 1 0 0 0
        // 0 0 0 0 0 0 0
        "Border",
        new int[7, 6],
        new List<Vector2I>
        {
          new (0, 3),
          new (0, 4),
          new (1, 2),
          new (2, 1),
          new (3, 1),
          new (4, 2),
          new (5, 2),
        },
        // TODO(minkezhang): Fix, this should be a single segment.
        [[new (0, 4), new (0, 3), new (1, 2), new (2, 1), new (3, 1), new (4, 2), new (5, 2)]]
      ),
      (
        // 0 0 0 0 0 0 0
        // 0 0 1 1 1 0 0
        // 0 0 1 0 1 0 0
        // 0 0 1 0 1 0 0
        // 0 0 0 1 0 0 0
        // 0 0 0 0 0 0 0
        "Loop",
        new int[7, 6],
        new List<Vector2I>
        {
          new (2, 2),
          new (3, 1),
          new (4, 2),
          new (2, 3),
          new (4, 3),
          new (2, 4),
          new (3, 4),
          new (4, 4),
        },
        [[
          new (2, 2),
          new (2, 3),
          new (2, 4),
          new (3, 4),
          new (4, 4),
          new (4, 3),
          new (4, 2),
          new (3, 1),
        ]]
      ),
    };

    foreach (var tc in configs)
    {
      var got = DF.X.TileMap.Lib.Algorithms.Contour.Get(ToBool(tc.data, tc.aux));

      bool s = (got.Count == tc.want.Count) && got.Zip(tc.want, (g, w) => g.SequenceEqual(w)).All(m => m);
      string m = String.Format(
          "{0}: Get() = {1}, want = {2}",
          tc.name,
          String.Join(", ", got.Select(c => String.Format("[{0}]", String.Join(", ", c)))),
          String.Join(", ", tc.want.Select(c => String.Format("[{0}]", String.Join(", ", c))))
      );
      AssertThat(s).OverrideFailureMessage(m).IsTrue();
    }
  }
}