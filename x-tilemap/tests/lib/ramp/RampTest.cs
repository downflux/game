using System;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace DF.X.TileMap.Tests.Lib.Ramp;

[TestSuite]
public class RampTest
{
  public static DF.X.TileMap.Model.Terrain ToTerrain(int[,] terrace)
  {
    DF.X.TileMap.Model.Terrain terrain = new(new Vector2I(terrace.GetLength(0), terrace.GetLength(1)));
    for (int i = 0; i < terrain.D.X; i++)
    {
      for (int j = 0; j < terrain.D.Y; j++)
      {
        Vector2I p = new Vector2I(i, j);
        terrain.Set(p, terrain.Get(p) with { Terrace = (DF.X.TileMap.Model.TerrainInfo.TerraceLevel)terrace[i, j] });
      }
    }

    return terrain;
  }

  [TestCase]
  [RequireGodotRuntime]
  public void TestMatch()
  {
    var configs = new (
      string name,
      DF.X.TileMap.Model.Terrain terrain,
      Vector2I s,
      DF.X.TileMap.Lib.Ramp.Direction want)[]
    {
      (
        "Simple/NoMatch",
        ToTerrain(new int[5, 6]
        {
          { 0, 2, 2, -1, -1, -1 },
          { 0, 0, 0, -1, -1, -1 },
          { 0, 0, 0, -1, -1, -1 },
          { 0, 0, 0, -1, -1, -1 },
          { 0, 0, 0, -1, -1, -1 },
        }),
        new (0, 0),
        DF.X.TileMap.Lib.Ramp.Direction.RAMP_CANDIDATE_NONE
      ),
      (
        "Simple/Exact",
        ToTerrain(new int[9, 6]
        {
          { 0, -1, -1, -1, -1, -1 },
          { 0, -1, -1, -1, -1, -1 },
          { 0, -1, -1, -1, -1, -1 },
          { 0, -1, -1, -1, -1, -1 },
          { 0, -1, -1, -1, -1, -1 },
          { 0, -1, -1, -1, -1, -1 },
          { 0, -1, -1, -1, -1, -1 },
          { 0, -1, -1, -1, -1, -1 },
          { 0, -1, -1, -1, -1, -1 },
        }),
        new (4, 0),
        DF.X.TileMap.Lib.Ramp.Direction.RAMP_CANDIDATE_NORTH_NE | DF.X.TileMap.Lib.Ramp.Direction.RAMP_CANDIDATE_NORTH_NW
      ),
      (
        "Simple/HalfMatch",
        ToTerrain(new int[5, 6]
        {
          { 0, -1, -1, -1, -1, -1 },
          { 0, 0, 0, -1, -1, -1 },
          { 0, 0, 0, -1, -1, -1 },
          { 0, 0, 0, -1, -1, -1 },
          { 0, 0, 0, -1, -1, -1 },
        }),
        new (0, 0),
        DF.X.TileMap.Lib.Ramp.Direction.RAMP_CANDIDATE_NORTH_NW
      ),
    };

    foreach (var tc in configs)
    {
      var got = DF.X.TileMap.Lib.Ramp.Lookup.Check(tc.terrain, tc.terrain.Get(tc.s));

      AssertThat(got).OverrideFailureMessage(
        String.Format("{0}: Check() = {1}, want = {2}", tc.name, got, tc.want)).IsEqual(tc.want);
    }
  }
}