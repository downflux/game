using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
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

	/// <summary>
	/// Enforce contours run clockwise around the higher terrace. This allows
	/// for us to consider ramp directions in the "normal" order, i.e. N to NE
	/// to E etc.
	/// </summary>
	/// <param name="inverted_y">
	/// 	Set to true when used in conjunction with Godot. Inverted Y-coordinates
	/// 	will reverse the rendered helicity.
	/// </param>
	public static List<Vector2I> ForceHelicity(int[,] terraces, List<Vector2I> c, bool inverted_y = false)
	{
		c = new List<Vector2I>(c);
		// Check the left side of the start of the contour. We can check the
		// concavity of the contour relative to its surroundings by checking
		// if the test cells are lower than the terrace level of the contour.
		//
		//   0 0 0
		//   c c c
		//   1 1 1
		//
		// This diagram assumes we are on the normal, non-inverted XY plane;
		// increasing y-values go up.
		//
		// Adjacent cells in the contour list are
		// 
		//   1. guaranteed to be neighbors in 2D space; and
		//   2. guaranteed to be a non-looping line segment.
		//
		// The contour is always on the higher terrace, and we arbitrarily
		// enforce that the contour must be clockwise, i.e. the first element
		// should be on the left side of this example. If this is  not the case,
		// we reverse the order of the contour. 
		if (c.Count >= 2)
		{
			bool success = false;
			bool is_clockwise = true;

			for (int i = 0; i < c.Count - 1 && !success; i++)
			{
				Vector2I a = c[i];
				Vector2I b = c[i + 1];

				Vector2I d = b - a;
				Vector2I n = new Vector2I(-Math.Sign(d.Y), Math.Sign(d.X));

				// Consider the first two cells of a contour [a, b], and assume they are
				// aligned with an axis.
				//
				//   0 0
				//   a b
				//   1 1
				//
				// We will need to check the left side of the vector ab. If the lower
				// terrace is on the left, the contour is already clockwise. However, if a
				// and b are on the edge of a map, there is no left side to test.
				// 
				//   a b
				//   1 1
				//
				// Therefore, we must fallback to testing the right side of ab. Here, the
				// contour is clockwise if the right side is of the same terrace height.
				//
				// Next, consider another contour which is in a diagonal.
				//
				//   0 b
				//   a 1
				//
				// Note that there is no way for the candidate test cell to be
				// out-of-bounds in a rectangular map.
				List<Vector2I> candidates = n.LengthSquared() == 1 ? [
					a + n,
					b + n,
				] : [
					a + new Vector2I((d.X - d.Y) / 2, (d.X + d.Y) / 2),
				];

				foreach (Vector2I p in candidates)
				{
					bool is_oob = p.X < 0 || p.Y < 0 || p.X >= terraces.GetLength(0) || p.Y >= terraces.GetLength(1);
					if (!is_oob)
					{
						success = true;
						is_clockwise &= terraces[c[0].X, c[0].Y] > terraces[p.X, p.Y];
					}
				}
			}

			if (!success)
			{
				is_clockwise = false;

				Vector2I a = c[0];
				Vector2I b = c[1];

				Vector2I d = b - a;
				Vector2I n = new Vector2I(-Math.Sign(d.Y), Math.Sign(d.X));
				List<Vector2I> candidates = [
					a - n,
					b - n,
				];

				foreach (Vector2I p in candidates)
				{
					bool is_oob = p.X < 0 || p.Y < 0 || p.X >= terraces.GetLength(0) || p.Y >= terraces.GetLength(1);
					if (!is_oob)
					{
						is_clockwise |= terraces[c[0].X, c[0].Y] <= terraces[p.X, p.Y];
					}
				}
			}

			if (inverted_y ^ !is_clockwise)
			{
				c.Reverse();
			}
		}

		return c;
	}
}