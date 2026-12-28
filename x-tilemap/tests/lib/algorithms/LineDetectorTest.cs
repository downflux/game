
using System;
using System.Collections.Generic;
using System.Linq;
using DF.X.TileMap.Model;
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
		var configs = new (string name, ContourInfo contour, float epsilon, List<ContourInfo> want)[]
		{
			(
				"Simple",
				new ContourInfo{
					Segment = new List<Vector2I>{ new Vector2I(0, 0), new Vector2I(0, 1)},
				},
				1f,
				[
					new ContourInfo{
						Segment = new List<Vector2I>{ new Vector2I(0, 0), new Vector2I(0, 1)},
					},
				]
			),
			(
				"Simple/Break",
				new ContourInfo{
					Segment = new List<Vector2I>{ new Vector2I(0, 0), new Vector2I(0, 10), new Vector2I(10, 10)},
				},
				1f,
				[
					new ContourInfo{
						Segment = new List<Vector2I>{ new Vector2I(0, 0), new Vector2I(0, 10)},
					},
					new ContourInfo{
						Segment = new List<Vector2I>{ new Vector2I(10, 10)},
					},
				]
			),
		};

		foreach (var tc in configs)
		{
			var got = DF.X.TileMap.Lib.Algorithms.LineDetector.Get(tc.contour, tc.epsilon);
			bool s = (got.Count == tc.want.Count) && got.Zip(tc.want, (g, w) => g.Segment.SequenceEqual(w.Segment)).All(m => m);
			string m = String.Format(
					"{0}: Get() = {1}, want = {2}",
					tc.name,
					String.Join(", ", got.Select(c => String.Format("[{0}]", String.Join(", ", c.Segment)))),
					String.Join(", ", tc.want.Select(c => String.Format("[{0}]", String.Join(", ", c.Segment))))
			);

			AssertThat(s).OverrideFailureMessage(m).IsTrue();
		}
	}
}