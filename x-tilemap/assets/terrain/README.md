Terrain
----

The sprites here will be the tileset used for the vertex bitmask lookup. Each
bitmask will consist of four bits, representing the cardinal directions NE, SE,
SW, NW. In the tileset, we consider the top of the tileset to be the northeast
direction. Each tile will be of 64 x 32 size, but will be encapsulated by 16px
on all sides resulting in a 96 x 80 sprite, which will allow for any additional
graphical flourishes in the sprites without changing the overall sprite size.

The sprites will be grouped by their `(X, Y)` leading bits --

```
       X
       0    1
       0 1  0 1

Y 0 0  A B  C D
    1  E F  G H

  1 0  I J  K L
    1  M N  O P
```

Which is to say,

```
A = 0000
B = 0100
F = 0101
...
```
