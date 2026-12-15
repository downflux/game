extends Node2D

class_name Cliff

func _ready() -> void:
	get_node("Top").y_sort_enabled = true
	get_node("Top").z_as_relative = true
	get_node("Bottom").y_sort_enabled = true
	get_node("Bottom").z_as_relative = true
	get_node("Bottom").z_index = -LibLayers.N
