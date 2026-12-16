Terrain
----

We will consider a game map to be an ordered set of "map layers". Each layer
consists of multiple, stacked Godot `TileMapLayer` objects, e.g. the "terrain",
"decoration", and "obstacle" layers, etc.

In order to simplify map generation, we will consider a 2D grid of *vertices*,
representing the height of the terrain at these points. For a flat tile, the
height will be the same at all four vertices. This vertex map may be generated
from a set of terrain (i.e. tile) heights.

```
     N

   2 1 0
W  1 1 0  E
   0 0 0

     S
```

Our tilemap will be limited to elevation changes of at most one level in between
vertices. That is, a set of vertices of the form

```
0 2
1 1
```

is forbidden, since there is an elevation change of two. This means that there
are at most 15[^1] combinations of vertices, which we will represent using a
bitmask.

Trivially, there will be only a single layer of terrain -- that is, we will not
support tunneling. Considering the goal is to create a map for an isometric RTS
game, we do not want to create a world in which units may be hidden from their
controllers. This may be a fun extension for the future, though.

## Cliffs

> [!Note]
> TODO(minkezhang): Implement cliff generation.

Consider the edge of an arbitrary cliff face in a tile map. This edge must have
some inherent 3D height (to cut off the bottom from the top of the cliff). We
may manually add predefined set pieces to the terrain height map (i.e. the
numbers-only object, not the Godot `TileMapLayer` construct). We may also
consider a separate noise generator which will define regions of "cliffs" vs.
"oceans", similar to the nested Perlin noise used for Minecraft world
generation.

## Bridges

> [!Note]
> TODO(minkezhang): Implement bridge support.

## Sources

* Lukasiewicz, Peter. 2019. *SuperTilemap*. GitHub.
  https://github.com/PetePete1984/SuperTilemap.

  > [!Note]
  > This repo gave the inspiration for using vertex-based map generation. No
  > code from this repo was used.

* Lague, Sebastion. 2019. *Coding Adventure: Marching Cubes*. YouTube.
  https://www.youtube.com/watch?v=M3iI2l0ltbE.

  > [!Note]
  > This is a motivating 3D example of the workflow we will be following
  > (roughly speaking, marching squares).

* Lague, Sebastion. 2016. *Procedural Landmass Generation (E01: Introduction)*.
  Youtube. https://www.youtube.com/watch?v=wbpMiKiSKm8.

[^1]: `0000` and `1111` are both valid values for the bitmask, but are identical
    tiles, so we will internally transform `1111` into `0000`.
