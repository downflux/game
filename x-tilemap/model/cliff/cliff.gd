extends Node2D

class_name Cliff

func _ready() -> void:
	get_node("Top").y_sorting = true
	get_node("Top").as_relative = true
	get_node("Bottom").y_sorting = true
	get_node("Bottom").z_as_relative = true
	get_node("Bottom").z_index = -LibLayers.N
