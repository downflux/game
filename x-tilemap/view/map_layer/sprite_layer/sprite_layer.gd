extends TileMapLayer

class_name SpriteLayer

enum SpriteLayerType {
	GROUND,
	DECORATION,
	OBSTACLE,
}

var _z_layer_lookup = {
	SpriteLayerType.GROUND:     LibLayers.Z.GROUND,
	SpriteLayerType.DECORATION: LibLayers.Z.DECORATION,
	SpriteLayerType.OBSTACLE:   LibLayers.Z.OBSTACLE,
}

@export var l: SpriteLayerType

func _ready():
	z_as_relative = true
	y_sort_enabled = true
	z_index = _z_layer_lookup[l]