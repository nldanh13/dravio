@tool
extends "res://tools/import_dragon.gd"
## Điểm nhập riêng cho assets/models/raw. Dùng chung bộ kiểm xương, LOD,
## vị trí sáu điểm hiệu ứng và thư viện chuyển động với art/dragons.

const ROTATE_Y_180: bool = false


func _post_import(scene: Node) -> Object:
	if ROTATE_Y_180 and get_source_file().get_base_dir() + "/" == RAW:
		for child: Node in scene.get_children():
			if child is Node3D:
				(child as Node3D).rotate_y(PI)
	return super(scene)
