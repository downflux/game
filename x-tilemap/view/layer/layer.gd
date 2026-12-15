@tool

extends Node2D

class_name Layer

@export var l: int = 0:
				set(value):
					if Engine.is_editor_hint():
						l = value
						position.y = LibLayers.ORIGIN.y - 16 * l
						z_index = LibLayers.N * l
						queue_redraw()


func _process(delta: float) -> void:
	pass

func _ready() -> void:
	if Engine.is_editor_hint():
		get_node("Ground").z_as_relative = true
		get_node("Ground").z_index = LibLayers.Z.GROUND
		get_node("Decoration").z_as_relative = true
		get_node("Decoration").z_index = LibLayers.Z.DECORATION
		get_node("Obstacle").z_as_relative = true
		get_node("Obstacle").z_index = LibLayers.Z.OBSTACLE
		get_node("Unit").z_as_relative = true
		get_node("Unit").z_index = LibLayers.Z.UNIT
		z_as_relative = true
