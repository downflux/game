class_name LibLayers

const ORIGIN: Vector2 = Vector2.ZERO

const MIN_HEIGHT  =  0
const MAX_HEIGHT  = 31
const NULL_HEIGHT = 32

# Number of individual z-layers in a single map layer.
const N: int = 3

# INDEX is the relative z-index of a layer to the height of the map.
#
# Broadly, we consider the following order
#
#   unit
#   decoration
#   ground
#
# A special case must be made for the tiles on the boundaries of map layers,
# i.e. cliffs and ramps. A cliff sprite will consist of two z-layers -- one
# which renders the "ground" on the top of the cliff, and one which renders
# the bottom and side of the cliff, that must exist on the same z-layer as the
# z-layer of the ground of the map layer below.
enum Z {
  GROUND = 0,
  CLIFF_TOP = GROUND,

  # The base of the cliff lies on the lower map layer, and therefore must
  # lie beneath the unit whose head may overlap the tiles.
  CLIFF_BOTTOM = GROUND - N,

  DECORATION = GROUND + 1,

  # Units and obstacles will be y-sorted.
  UNIT    = GROUND + 2,
  OBSTACLE = UNIT,
}