class_name DragonModel
extends Node3D
## Hình rồng dùng ngoài đảo: sân đấu và khung ảnh. Mặt nhìn về +Z, chân ở y = 0.

var height: float = 2.0
var _tween: Tween


func _init(species_id: String, age: DragonState.Age = DragonState.Age.ADULT) -> void:
	var species: Catalog.Species = Catalog.p1().species(species_id)
	var size: float = DragonView.SIZES[age]
	height = 2.0 * size
	scale = Vector3.ONE * size
	DragonView.build(self, species.color if species != null else Color("6fae55"), species.accent if species != null else Color("cfe3a0"))


func play(clip: StringName) -> void:
	if clip != &"defeat":
		return
	if Settings.reduced_motion or not is_inside_tree():
		rotation_degrees.x = -80
		return
	_tween = create_tween()
	_tween.tween_property(self, "rotation_degrees:x", -80.0, 0.45).set_ease(Tween.EASE_IN).set_trans(Tween.TRANS_QUAD)
