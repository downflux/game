extends Resource

class_name HeightMap

var _vertex_map: VertexMap

# The sprite for each cell is determined by the marching square algorithm. We
# will store the vertices of each cell using a bitmask
#
#   NE | SE | SW | NW
#
# Because we will be building the tilemap tier by tier, we need a special vertex
# value of NULL, which represents an empty cell.
const VERTEX_NULL: int = 0
const VERTEX_NE: int = 1
const VERTEX_SE: int = 2
const VERTEX_SW: int = 4
const VERTEX_NW: int = 8

var _ts: Array[int]  # (NE | SE | SW | NW)

# TODO(minkezhang): Because we are working with isometric maps, a rectangular
# map will not fill out a horizontal monitor correctly. The map will need to
# cut a cell from each column in the final output.
#
# Example:
#
#     1 x 1 x 0
#     0 1 2 1 0
#     1 1 1 1 0
#     x 1 x 1 x
var _hs: Array[int]

var _buf: Array[int]

func _init(v: VertexMap) -> void:
	_vertex_map = v.duplicate()

	_buf = []
	_buf.resize(_vertex_map.d().x * _vertex_map.d().y)

	for t in range(LibLayers.MIN_HEIGHT, LibLayers.MAX_HEIGHT):
		_buf.fill(LibLayers.NULL_HEIGHT)

		for i in range(d().x * d().y):
			h = _vertex_map.height(



		for i in range(_vertex_map.d().x):
			for j in range(_vertex_map.d().y):
				h = min(
					_vertex_map.height(Vector2i(i, j)),          # NW
					_vertex_map.height(Vector2i(i + 1, j)),      # NE
					_vertex_map.height(Vector2i(i + 1, j + 1)),  # SE
					_vertex_map.height(Vector2i(i, j + 1))       # SW
				)
				_hs[d().x * i + j] = h

				_buf[d().x * i + j] = (
					_vertex_map.height(Vector2i(i, j)) - h,
					_vertex_map.height(Vector2i(i + 1, j)) - h,
					_vertex_map.height(Vector2i(i + 1, j + 1)) - h,
					_vertex_map.height(Vector2i(i, j + 1)) - h
				)


				_ts[d().x * i + j] = (
					_vertex_map.height(Vector2i(i, j)) - h
				)


func height(v: Vector2i) -> int:
  return _hs[d().x * v.x + v.y ]

func d() -> Vector2i:
	return _vertex_map.d() + Vector2i(1, 1)