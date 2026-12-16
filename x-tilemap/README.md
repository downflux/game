TileMap
----

> [!Note]
> TODO(minkezhang): Disambiguate and refactor files and terminology between map
> "tiers" (ramps go up and down tiers), z-indicies, and Godot `TileMapLayer`
> instances.

We will consider a game map to be an ordered set of "map layers". Each layer
consists of multiple, stacked Godot `TileMapLayer` objects, e.g. the "terrain",
"decoration", and "obstacle" layers, etc.

In order to simplify map generation, we will consider a 2D grid of *vertices*,
representing the height of the terrain at these points.

```
# vertex map

     N

   2 1 0
W  1 1 0  E
   0 0 0

     S
```

Our tilemap will be limited to elevation changes of at most one level in between
vertices. That is, a set of vertices of the form

```
# invalid vertex map

0 2
1 1
```

is forbidden, since there is an elevation change of two. This means that there
are at most 15[^1] combinations of vertices, which we will represent using a
bitmask.

## Marching Square

Given a vertex map, we can build the boundaries between different heights (i.e.
the ramps) using the Marching Square algorithm[^2].

Extend the map first such that the tiles outside the existing map border are of
the same height as the adjacent ones --

```
# vertex map

0   0 1
  ----- # border
0 | 0 1
1 | 1 0
```

Then, iterate through the vertex values of the map `min <= t < max`, using each
value as the input threshold `t` for Marching Squares; build a ternary
classification grid for all values based on the test `v - 1 <= t < v`. For each
2 x 2 set of vertices with non-null values, we will replace with the associate
tile sprite in the Godot `TileMapLayer` of map layer `t` (offset by 16px).

Trivially, there will be only a single layer of terrain -- that is, we will not
support tunneling. Considering the goal is to create a map for an isometric RTS
game, we do not want to create a world in which units may be hidden from their
controllers. This may be a fun extension for the future, though.

## Map Generation

> [!Note]
> Add Perlin noise vertex generator. Add terrace support for cliffs. See
> https://www.reddit.com/r/godot/comments/m84cqm/ for potentially more reading
> sources.

## Map Editor

> [!Note]
> TODO(minkezhang): Implement a map editor.

## Rendering

> [!Note]
> TODO(minkezhang): Explain 2D cliff sprite z-index tricks.

> [!Note]
> TODO(minkezhang): Split terrain layer into "collision" and "sprite" sublayer.
> The overarching Godot map object should have a biome enum, e.g. `CITY`,
> `GRASS`, `SNOW`, etc. which will change the spritesheets used (and change map
> lighting shaders if applicable).

## Z-Indexing

> [!Note]
> TODO(minkezhang): Explain how we have a `Node2D` parent which contains the
> terrain, decoration, and buildings, each on their own z-layer. The z-layer of
> the `Unit` `Node2D` child will be above all of these layers for the current
> map layer.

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

* Patel, Amit. 2022. *Making maps with noise functions*. Red Blob Games.
  https://www.redblobgames.com/maps/terrain-from-noise/.

[^1]: `0000` and `1111` are both valid values for the bitmask, but are identical
    tiles, so we will internally transform `1111` into `0000`.
[^2]: https://en.wikipedia.org/wiki/Marching_squares
