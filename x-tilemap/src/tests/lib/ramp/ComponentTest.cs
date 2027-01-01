using System;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace DF.X.TileMap.Tests.Lib.Ramp;

[TestSuite]
public class ComponentTest
{
  private static DF.X.TileMap.Lib.Ramp.Ramp Ramp(DF.X.TileMap.Lib.Ramp.Face face)
  {
    foreach (DF.X.TileMap.Lib.Ramp.Ramp r in DF.X.TileMap.Lib.Ramp.Registry.templates)
    {
      if (r.Face == face)
      {
        return r;
      }
    }
    return new DF.X.TileMap.Lib.Ramp.Ramp();
  }

  private static DF.X.TileMap.Model.Terrain ToTerrain(int[,] terrace)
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
      DF.X.TileMap.Lib.Ramp.Component component,
      DF.X.TileMap.Model.Terrain terrain,
      Vector2I s,
      bool want)[]
    {
      (
        "NoMatch/Trivial",
        ComponentTest.Ramp(DF.X.TileMap.Lib.Ramp.Face.FACE_NORTH).Body,
        ToTerrain(new int[1, 1]{ { 0 } }),
        new (0, 0),
        false
      ),
      (
        "NoMatch/Mismatch",
        ComponentTest.Ramp(DF.X.TileMap.Lib.Ramp.Face.FACE_NORTH).Body,
        ToTerrain(new int[1, 8]{ { 1, 1, /* ti */ 1, 1, 0, 0, 0, 0 } }),
        new (0, 2),
        true
      ),
      (
        "NoMatch/OOB",
        ComponentTest.Ramp(DF.X.TileMap.Lib.Ramp.Face.FACE_NORTH).Body,
        ToTerrain(new int[1, 6]{ { 1, 1, 1, 0, 0, /* ti */ 0 } }),
        new (0, 5),
        true
      ),
      (
        "NoMatch/WrongTerrace",
        ComponentTest.Ramp(DF.X.TileMap.Lib.Ramp.Face.FACE_NORTH).Body,
        ToTerrain(new int[1, 6]{ { 1, 2, /* ti */ 1, 0, 0, 0 } }),
        new (0, 2),
        true
      ),
      (
        "Match/Exact",
        ComponentTest.Ramp(DF.X.TileMap.Lib.Ramp.Face.FACE_NORTH).Body,
        ToTerrain(new int[1, 6]{ { 1, 1, /* ti */ 1, 0, 0, 0 } }),
        new (0, 2),
        true
      ),
      (
        "Match/Submatch",
        ComponentTest.Ramp(DF.X.TileMap.Lib.Ramp.Face.FACE_NORTH).Body,
        ToTerrain(new int[1, 8]{ { 1, 1, 1, /* ti */ 1, 0, 0, 0, 0 } }),
        new (0, 3),
        true
      ),
      /*
      (
        "Simple/Exact",
        ComponentTest.Ramp(DF.X.TileMap.Lib.Ramp.Face.FACE_SOUTH).Head,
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
        true
      ),
      (
        "Simple/HalfMatch",
        ComponentTest.Ramp(DF.X.TileMap.Lib.Ramp.Face.FACE_SOUTH).Head,
        ToTerrain(new int[5, 6]
        {
          { 0, -1, -1, -1, -1, -1 },
          { 0, 0, 0, -1, -1, -1 },
          { 0, 0, 0, -1, -1, -1 },
          { 0, 0, 0, -1, -1, -1 },
          { 0, 0, 0, -1, -1, -1 },
        }),
        new (0, 0),
        true
      ),
       */
    };

    foreach (var tc in configs)
    {
      var got = tc.component.Match(tc.terrain, tc.terrain.Get(tc.s), true);
      AssertBool(got).OverrideFailureMessage(
        String.Format("{0}: Match() = {1}, want = {2}", tc.name, got, tc.want)).Equals(tc.want);
    }
  }
}