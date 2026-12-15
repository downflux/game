extends Node2D

class_name Layer

@export var l: int

func _ready() -> void:
  z_as_relative = true
  get_node("Ground").z_as_relative = true
  get_node("Ground").z_index = LibLayers.N * l
  get_node("Decoration").z_as_relative = true
  get_node("Decoration").z_index = LibLayers.N * l + 1
  get_node("Obstacle").z_as_relative = true
  get_node("Obstacle").z_index = LibLayers.N * l + 2
  get_node("Unit").z_as_relative = true
  get_node("Unit").z_index = LibLayers.N * l + 3
