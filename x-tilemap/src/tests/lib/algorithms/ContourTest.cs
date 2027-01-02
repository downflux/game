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
	public void TestForceHelicity()
	{
		var configs = new (string name, int[,] data, List<Vector2I> c, List<Vector2I> want)[]
		{
			(
				"Simple/NoOp",
				new int[3, 3]
				{
					/*       y =  0  1  2 */
					/* x = 0 */ { 0, 0, 0 },
					/*     1 */ { 1, 1, 1 },
					/*     2 */ { 1, 1, 1 },
				},
				[new (1, 0)],
				[new (1, 0)]
			),
			(
				"Simple/Clockwise",
				new int[3, 3]
				{
					/*       y =  0  1  2 */
					/* x = 0 */ { 0, 0, 0 },
					/*     1 */ { 1, 1, 1 },
					/*     2 */ { 1, 1, 1 },
				},
				[new (1, 0), new (1, 1), new (1, 2)],
				[new (1, 0), new (1, 1), new (1, 2)]
			),
			(
				"Simple/Counterclockwise",
				new int[3, 3]
				{
					{ 0, 0, 0 },
					{ 1, 1, 1 },
					{ 1, 1, 1 },
				},
				[new (1, 2), new (1, 1), new (1, 0)],
				[new (1, 0), new (1, 1), new (1, 2)]
			),
			(
				"OOB/Clockwise",
				new int[3, 3]
				{
					{ 1, 0, 0 },
					{ 1, 1, 0 },
					{ 1, 1, 1 },
				},
				[new (0, 0), new (1, 1), new (2, 2)],
				[new (0, 0), new (1, 1), new (2, 2)]
			),
			(
				"OOB/Counterclockwise",
				new int[3, 3]
				{
					{ 1, 0, 0 },
					{ 1, 1, 0 },
					{ 1, 1, 1 },
				},
				[new (2, 2), new (1, 1), new (0, 0)],
				[new (0, 0), new (1, 1), new (2, 2)]
			),
			(
				"Checkerboard/Clockwise",
				new int[3, 3]
				{
					{ 1, 0, 1 },
					{ 1, 1, 1 },
					{ 1, 1, 1 },
				},
				[new (0, 0), new (1, 1), new (0, 2)],
				[new (0, 0), new (1, 1), new (0, 2)]
			),
			(
				"Checkerboard/Counterclockwise",
				new int[3, 3]
				{
					{ 1, 0, 1 },
					{ 1, 1, 1 },
					{ 1, 1, 1 },
				},
				[new (0, 2), new (1, 1), new (0, 0)],
				[new (0, 0), new (1, 1), new (0, 2)]
			),
			(
				// Consider the contour
				//
				//  1 0 0
				//  a b c
				//
				// This occurs when our contour specifies cells must be orthogonal to
				// each other, and due to e.g. line decomposition, thec contour is
				// truncated in the corner piece a.
				//
				// Testing only the left side of the ab segment at a will surface the
				// higher terrace, which would mean the segment is treated incorrectly
				// as orientated counterclockwise.
				//
				// This test ensures we are checking some minimum threshold of cells to
				// ensure these corner cases do not occur.
				//
				// Note that the case
				//
				// 1 1 0 0
				// a b c d
				//
				// Should never occur in our map generation.
				"L",
				new int[3, 2]
				{
					{ 1, 1 },
					{ 1, 0 },
					{ 1, 0 },
				},
				[ new (0, 0), new (1, 0), new (2, 0) ],
				[ new (0, 0), new (1, 0), new (2, 0) ]
			),
			(
				"L/Orthogonal",
				new int[3, 2]
				{
					{ 1, 1 },
					{ 1, 0 },
					{ 1, 0 },
				},
				[ new (0, 1), new (0, 0), new (1, 0), new (2, 0) ],
				[ new (0, 1), new (0, 0), new (1, 0), new (2, 0) ]
			),
			(
				"L/Diagonal",
				new int[3, 2]
				{
					{ 1, 1 },
					{ 1, 0 },
					{ 1, 0 },
				},
				[ new (0, 1), new (1, 0), new (2, 0) ],
				[ new (0, 1), new (1, 0), new (2, 0) ]
			),
		};

		foreach (var tc in configs)
		{
			var got = DF.X.TileMap.Lib.Algorithms.Contour.ForceHelicity(tc.data, tc.c);

			bool s = got.SequenceEqual(tc.want);

			string m = String.Format(
					"{0}: Get() = [{1}], want = [{2}]",
					tc.name,
					string.Join(", ", got),
					string.Join(", ", tc.want));
			AssertThat(s).OverrideFailureMessage(m).IsTrue();
		}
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
        // Check that if we make contact with a line segment from the middle,
        // both sides of the line segment are merged in the returned contour.
        // 0 0 0 0 0 0 0
        // 1 0 0 0 0 0 0
        // s 0 0 0 0 0 0
        // 0 1 0 0 1 1 0
        // 0 0 1 1 0 0 0
        // 0 0 0 0 0 0 0
        "MergeDirections",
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
				[[new (5, 2), new (4, 2), new (3, 1), new (2, 1), new (1, 2), new (0, 3), new (0, 4)]]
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
			(
        // 0 0 0 0 0 0 0 0 0
        // 0 1 1 1 1 1 1 1 0
        // 0 1 0 0 0 0 0 1 0
        // 0 1 0 1 1 1 0 1 0
        // 0 1 0 1 0 1 0 1 0
        // 0 1 0 1 1 1 0 1 0
        // 0 1 0 0 0 0 0 1 0
        // 0 1 1 1 1 1 1 1 0
        // 0 0 0 0 0 0 0 0 0
        "Donut",
				new int[9, 9],
				new List<Vector2I>
				{
          // Outer loop.
          new (1, 1), new (1, 2), new (1, 3), new (1, 4), new (1, 5), new (1, 6), new (1, 7),
					new (2, 7), new (3, 7), new (4, 7), new (5, 7), new (6, 7), new (7, 7),
					new (7, 6), new (7, 5), new (7, 4), new (7, 3), new (7, 2), new (7, 1),
					new (6, 1), new (5, 1), new (4, 1), new (3, 1), new (2, 1),

          // Inner loop.
          new (3, 3), new (3, 4), new (3, 5),
					new (4, 5), new (5, 5),
					new (5, 4), new (5, 3),
					new (4, 3),
				},
				[[
					new (1, 1), new (1, 2), new (1, 3), new (1, 4), new (1, 5), new (1, 6), new (1, 7),
					new (2, 7), new (3, 7), new (4, 7), new (5, 7), new (6, 7), new (7, 7),
					new (7, 6), new (7, 5), new (7, 4), new (7, 3), new (7, 2), new (7, 1),
					new (6, 1), new (5, 1), new (4, 1), new (3, 1), new (2, 1),
				],
				[
					new (3, 3), new (3, 4), new (3, 5),
					new (4, 5), new (5, 5),
					new (5, 4), new (5, 3),
					new (4, 3),
				]]
			),
			(
        // 0 0 0 0 0
        // 0 1 1 1 0
        // 0 1 1 1 0
        // 0 1 1 1 0
        // 0 0 0 0 0
        "NoFill",
				new int[5, 5],
				new List<Vector2I>
				{
					new (1, 1), new (1, 2), new (1, 3),
					new (2, 3), new (3, 3),
					new (3, 2), new (3, 1),
					new (2, 1),

					new (2, 2),
				},
				[[
					new (1, 1), new (1, 2), new (1, 3),
					new (2, 3), new (3, 3),
					new (3, 2), new (3, 1),
					new (2, 1),
				],
				[
					new (2, 2),
				]]
			),
			(
        // 1 1 1
        // 1 0 1
        // 1 1 1
        "OOB",
				new int[3, 3],
				new List<Vector2I>
				{
					new (0, 0), new (0, 1), new (0, 2),
					new (1, 2), new (2, 2),
					new (2, 1), new (2, 0),
					new (1, 0),
				},
				[[
					new (0, 0), new (0, 1), new (0, 2),
					new (1, 2), new (2, 2),
					new (2, 1), new (2, 0),
					new (1, 0),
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