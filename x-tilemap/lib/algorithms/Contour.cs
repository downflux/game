using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Godot;
using Microsoft.CodeAnalysis;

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
	private enum ingress_direction
	{
		NORTH,
		NORTHEAST,
		EAST,
		SOUTHEAST,
		SOUTH,
		SOUTHWEST,
		WEST,
		NORTHWEST
	}

	private static List<Vector2I> neighbors = [
			new Vector2I( 0,  1),  // N
      new Vector2I( 1,  1),  // NE
      new Vector2I( 1,  0),  // E
      new Vector2I( 1, -1),  // SE
      new Vector2I( 0, -1),  // S
      new Vector2I(-1, -1),  // SW
      new Vector2I(-1,  0),  // W
      new Vector2I(-1,  1),  // NW
	];

	public static List<List<Vector2I>> Get(bool[,] data)
	{
		Dictionary<Vector2I, bool> closed = new();
		List<List<Vector2I>> contours = new();

		for (int x = 0; x < data.GetLength(0); x++)
		{
			for (int y = 0; y < data.GetLength(1); y++)
			{
				Vector2I s = new(x, y);

				// Not applicable to our game, as a mask is only for cliffs which by
				// definition may not be clustered. However, for completeness, ignore
				// the interior of a blob, as we only care about the contour. Since
				// the interior of a blob is surrounded by contour cells, it itself
				// will not be picked up as a contour, but is not in the set of visited
				// cells.
				bool is_empty_adjacent = (y == 0) || !data[x, y - 1];

				// Only look for a new contour if this cell has not been visited.
				if (data[x, y] && !closed.ContainsKey(s) && is_empty_adjacent)
				{
					List<Vector2I> c = Contour.get(data, s);
					// We have already visited all cells along a contour. We don't need
					// to generate the same contour starting from a different point.
					foreach (Vector2I p in c)
					{
						closed[p] = true;
					}

					contours.Add(c);
				}
			}
		}
		return contours;
	}

	private static List<Vector2I> get(bool[,] data, Vector2I s)
	{
		// List of visited nodes and their immediately previous neighbors. We have
		// detected a loop when we reach such a (node, prev) pair.
		Dictionary<Vector2I, HashSet<Vector2I>> closed = new();

		// Due to the way that Radial Sweep works, all contours returned are loops,
		// including line segments, which returns as an A --> B --> A sequence.
		List<Vector2I> loop = [];

		// We always first enter the cell by incrementing +y, which enters from the
		// south.
		Vector2I prev = s + Contour.neighbors[(int)Contour.ingress_direction.SOUTH];
		Vector2I curr = s;

		bool found;

		do
		{
			if (closed.ContainsKey(curr) && closed[curr].Contains(prev))
			{
				break;
			}

			// If there is a hit, then append the neighbor to the contour and mark
			// this specific (next, curr) pair as visited.
			if (!closed.ContainsKey(curr))
			{
				closed[curr] = new();
			}

			closed[curr].Add(prev);

			loop.Add(curr);

			found = false;
			Contour.ingress_direction d = (Contour.ingress_direction)Contour.neighbors.IndexOf(prev - curr);

			for (int n_offset = 0; n_offset < Contour.neighbors.Count; n_offset++)
			{
				// Calculate neighbor, resuming from the next unvisited cell.
				Vector2I next = curr + Contour.neighbors[(n_offset + 1 + (int)d) % Contour.neighbors.Count];

				// OOB
				if (next.X < 0 || next.X >= data.GetLength(0) || next.Y < 0 || next.Y >= data.GetLength(1))
				{
					continue;
				}

				// Miss.
				if (!data[next.X, next.Y])
				{
					continue;
				}

				found = true;

				prev = curr;
				curr = next;
				break;
			}
		} while (found);

		// A line segment will be added in revers in the above algorithm. Remove the
		// backwards portion of the contour.

		bool is_line = true;
		// [A, B, C, B, A] will only look at A and B
		for (int i = 0; i < loop.Count / 2; i++)
		{
			if (loop[i] != loop[^(i + 1)])
			{
				is_line = false;
				break;
			}
		}

		if (is_line)
		{
			return loop.Slice(0, loop.Count / 2 + 1);
		}

		// Remove trailing cell in the contour is a complete loop.
		if (loop.Count > 1 && loop[0] == loop[^1])
		{
			loop.RemoveAt(loop.Count - 1);
		}

		return loop;
	}
}
