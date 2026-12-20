extends Resource

class_name VertexMap

var _d: Vector2i

# _vs is a vertex map tracking the height of each vertex. Heights are selected
# from the closed interval [MIN_HEIGHT, MAX_HEIGHT].
var _vs: Array[int]

func _init(d: Vector2i) -> void:
  _d.x = d.x
  _d.y = d.y

  _vs = []
  _vs.resize(_d.x * _d.y)

func vertex(v: Vector2i) -> int:
  return _vs[_d.x * v.x + v.y ]

func d() -> Vector2i:
  return _d