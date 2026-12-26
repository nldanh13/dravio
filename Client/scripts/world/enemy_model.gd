class_name EnemyModel
extends Node3D
## Kẻ địch PvE: model của họa sĩ (tools/import_buildings.gd), loài chưa có thì nặn bằng tools/models/enemy_sculptor.gd.
## Mặt nhìn về +Z, chân ở y = 0.

const FOLDER: String = "res://assets/models/enemies/"

var height: float
var _boss: bool
var _breath: Tween


func _init(enemy: PveCatalog.Enemy) -> void:
	_boss = enemy.boss
	var body: MeshInstance3D = MeshInstance3D.new()
	body.name = "Body"
	body.mesh = load(FOLDER + enemy.id + ".res") as Mesh
	# Model của họa sĩ mang ảnh màu riêng.
	if body.mesh.surface_get_material(0) == null:
		body.material_override = preload("res://assets/models/model.tres")
	add_child(body)
	var size: float = 1.75 if _boss else 1.35
	scale = Vector3.ONE * size
	height = body.mesh.get_aabb().end.y * size


func _ready() -> void:
	Settings.changed.connect(_breathe)
	_breathe()


## Hình không có xương, nên nhịp thở là co giãn nhẹ cả thân.
func _breathe() -> void:
	if _breath != null:
		_breath.kill()
		scale.y = scale.x
	if Settings.reduced_motion:
		return
	_breath = create_tween().set_loops()
	var beat: float = 0.9 if _boss else 0.7
	_breath.tween_property(self, "scale:y", scale.x * 1.035, beat).set_trans(Tween.TRANS_SINE)
	_breath.tween_property(self, "scale:y", scale.x, beat).set_trans(Tween.TRANS_SINE)


func play(clip: StringName) -> void:
	if clip != &"defeat":
		return
	if _breath != null:
		_breath.kill()
	if Settings.changed.is_connected(_breathe):
		Settings.changed.disconnect(_breathe)
	if Settings.reduced_motion or not is_inside_tree():
		hide()
		return
	var fall: Tween = create_tween().set_parallel()
	fall.tween_property(self, "rotation_degrees:z", 75.0, 0.35).set_ease(Tween.EASE_IN).set_trans(Tween.TRANS_QUAD)
	fall.tween_property(self, "scale", Vector3.ONE * 0.01, 0.35).set_delay(0.35)
	fall.chain().tween_callback(hide)
