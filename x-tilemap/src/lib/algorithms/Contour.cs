using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace DF.X.TileMap.Lib.Algorithms;

/// <summary>
/// Find a list of contours for a given 2D binary mask.
/// 
/// This class implements the Radial Sweep algorithm. See
/// https://www.imageprocessingplace.com/downloads_V3/root_downloads/tutorials/contour_tracing_Abeer_George_Ghuneim/raymain.html
/// for more details.
/// </summary>
public static class Contour
{
	private enum Direction
	{ N, NE, E, SE, S, SW, W, NW }
	private static readonly List<Direction> clockwise_order = [Direction.NE, Direction.E, Direction.SE, Direction.S, Direction.SW, Direction.W, Direction.NW, Direction.N];
	private static readonly List<Direction> counterclockwise_order = [Direction.NW, Direction.W, Direction.SW, Direction.S, Direction.SE, Direction.E, Direction.NE, Direction.N];
	private static Dictionary<Direction, Vector2I> offset = new Dictionary<Direction, Vector2I>
	{
		{ Direction.N,  new Vector2I( 0,  1) },
		{ Direction.NE, new Vector2I( 1,  1) },
		{ Direction.E,  new Vector2I( 1,  0) },
		{ Direction.SE, new Vector2I( 1, -1) },
		{ Direction.S,  new Vector2I( 0, -1) },
		{ Direction.SW, new Vector2I(-1, -1) },
		{ Direction.W,  new Vector2I(-1,  0) },
		{ Direction.NW, new Vector2I(-1,  1) },

	};
	/// <summary>
	/// Runs the radial sweep algorithm on a set of 2D points and returns a
	/// contour of the given input. We assume that the input contains either a
	/// line segment or a complete loop without any other intersecting line
	/// segments in a lollipop shape.
	/// 
	/// The returned contour will
	/// 
	/// <list type="number">
	/// <item>
	/// 	<description>
	/// 		visit each node once and only once; and
	///		</description>
	/// </item>
	/// <item>
	/// 	<description>
	/// 		guarantee adjacent nodes in the contour are physically next to one
	/// 		another
	/// 	</description>
	/// </item>
	/// </list>
	/// 
	/// Consider an "ininity" loop projected onto a 2D grid, which may occur if
	/// there are land bridges in the terrain map (note that there will never be
	/// one tile-wide dips or spikes due to smoothing).
	/// <code>
	/// y
	/// ^
	/// | - - - - - - - - -
	/// | - - 1 1 1 1 1 - -
	/// | - 1 - - 1 - - 1 -
	/// | - b - - 1 - - 1 -
	/// | - - s a 1 1 1 - -
	/// |------------------> x
	/// </code>
	/// 
	/// Assume we approach <c>s</c> from the <c>{ x++ { y++ } }</c> loop pattern;
	/// we must be consistent when we apply the neighbor exploration order (either
	/// clockwise or counterclockwise) consistently with the first node to expand
	/// after <c>s</c>. WLOG, a counterclockwise order <b>must</b> explore
	/// <c>a</c> first.
	/// 
	/// Here, the inner set of tiles will never be explored in either direction.
	/// </summary>
	/// <returns></returns>
	public static List<Vector2I> RadialSweep(bool[,] data, Vector2I s)
	{
		// Incoming phantom node assumes "normal" travel is a doubly-nested loop
		// of the form { x++ { y++ } }, which is to say we will always approach from
		// the bottom. We assume the forward case will also be clockwise.
		return Contour.sweep(
			data,
			s + Contour.offset[Direction.S],
			s,
			true,
			new HashSet<Vector2I>());
	}

	public static List<Vector2I> sweep(
		bool[,] data,
		Vector2I prev,
		Vector2I curr,
		bool is_forward,
		HashSet<Vector2I> closed)
	{
		List<Vector2I> segment = [];

		Vector2I s = curr;

		while (true)
		{
			// Loop.
			if (!closed.Add(curr))
			{
				return segment;
			}

			segment.Add(curr);

			// See docstring. This is equivalent to b - s, which points to b.
			Contour.Direction d = Contour.offset.FirstOrDefault(x => x.Value == prev - curr).Key;

			bool is_island = true;

			List<Contour.Direction> order = is_forward ? Contour.clockwise_order : Contour.counterclockwise_order;
			foreach (Contour.Direction dd in order)
			{
				Vector2I next = curr + Contour.offset[(Contour.Direction)(((int)d + (int)dd) % Contour.clockwise_order.Count)];
				bool is_oob = next.X < 0 || next.Y < 0 || next.X >= data.GetLength(0) || next.Y >= data.GetLength(1);
				bool is_hit = !is_oob && data[next.X, next.Y];

				if (!is_hit)
				{
					continue;
				}

				is_island = false;

				bool is_line_end = next - curr == prev - curr;

				if (is_line_end)
				{
					if (is_forward)
					{
						closed.Remove(s);

						// Skip the first element of the forward-looking list, as we are
						// returning the same element in reverse.
						return Contour.sweep(
							data,
							// This is the "previous" segment in the direction of travel.
							segment[1],
							s,
							false,
							closed).Concat(segment.Skip(1)).ToList();
					}
					else
					{
						return segment.AsEnumerable().Reverse().ToList();
					}
				}

				prev = curr;
				curr = next;

				break;
			}

			if (is_island)
			{
				return segment;
			}
		}
	}

	public static List<List<Vector2I>> Get(bool[,] data)
	{
		bool[,] mutable = (bool[,])data.Clone();
		List<List<Vector2I>> segments = new();

		for (int i = 0; i < mutable.GetLength(0); i++)
		{
			for (int j = 0; j < mutable.GetLength(1); j++)
			{
				if (mutable[i, j])
				{
					List<Vector2I> s = Contour.RadialSweep(mutable, new Vector2I(i, j));
					if (s.Count > 0)
					{
						segments.Add(s);
					}

					foreach (Vector2I p in s)
					{
						mutable[p.X, p.Y] = false;
					}
				}
			}
		}

		return segments;
	}

	private static readonly Vector2I[] ns =
	[
		new(-1, -1), new(0, -1), new(1, -1),
		new(-1,  0),             new(1,  0),
		new(-1,  1), new(0,  1), new(1,  1),
	];

	/// <summary>
	/// Enforce contours run clockwise around the higher terrace. This allows for
	/// us to consider ramp directions in the "normal" order, i.e. N to N to NE
	/// etc.
	/// </summary>
	public static List<Vector2I> ForceHelicity(int[,] terraces, List<Vector2I> c)
	{
		if (c.Count < 2)
		{
			return c;
		}

		// We are calculating a weighted sum of the "sidedness" of the cliff, where
		// we take into account all neighbors of the points along the curve and
		// their sign difference from the defined curve terrace. We consider a curve
		// (a, b) to run clockwise if most of the neighbors on the "right" side of
		// the curve are at the same terrace level.
		//
		//   0 0 b 1
		//   0 / 1 1
		//   0 | 1 1
		//   0 a 1 1
		//
		// We weigh each neighbor's contribution to the sum by calculating its
		// subtended angle to the curve. The smaller the angle, the smaller the
		// contribution. We approximate the subtended angle between a point n off
		// the curve to a point m on the curve, with localized curve direction d as
		//
		//   theta ~ || d x (n - m) || / || n - m || ** 2
		//
		// Note that this is the midpoint approximation for the subtended angle,
		// where m = (a + b) / 2.
		float is_clockwise = 0f;

		for (int i = 0; i < c.Count - 1; i++)
		{
			Vector2I a = c[i];
			Vector2I b = c[i + 1];

			Godot.Vector2 d = b - a;
			Godot.Vector2 m = (Godot.Vector2)(a + b) * 0.5f;

			HashSet<Vector2I> neighbors = new();

			neighbors.Clear();

			foreach (Vector2I p in new List<Vector2I> { a, b })
			{

				foreach (Vector2I offset in Contour.ns)
				{
					Vector2I n = p + offset;
					if (n.X < 0 || n.Y < 0 || n.X >= terraces.GetLength(0) || n.Y >= terraces.GetLength(1))
					{
						continue;
					}

					neighbors.Add(n);
				}
			}


			foreach (Vector2I n in neighbors)
			{
				Godot.Vector2 r = n - m;
				float rsq = r.LengthSquared();
				if (rsq == 0)
				{
					continue;
				}

				float ic = terraces[n.X, n.Y] < terraces[a.X, a.Y] ? 1 : -1;
				is_clockwise += ic * (d.Cross(r) / rsq);
			}
		}

		c = c.Select(x => x).ToList();

		if (is_clockwise < 0)
		{
			c.Reverse();
		}

		return c;
	}
}