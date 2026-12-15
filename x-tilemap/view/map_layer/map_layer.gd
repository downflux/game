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
		get_node("Unit").z_as_relative = true
		get_node("Unit").z_index = LibLayers.Z.UNIT
		get_node("Unit").y_sort_enabled = true
		
		z_as_relative = true
