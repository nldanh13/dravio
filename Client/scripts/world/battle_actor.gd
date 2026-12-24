class_name BattleActor
extends Node3D
## Một đơn vị trên sân: đứng yên một chỗ, nhào tới khi đánh và giật nhẹ khi trúng. Hình bên trong tự lo dáng gục.

## Rồng trưởng thành hơi nhỏ lại để năm con đứng vừa sân.
const DRAGON_SCALE: float = 0.85

var height: float = 1.0
var element: String = ""
var _rig: Node3D = Node3D.new()
var _dragon: DragonModel
var _enemy: EnemyModel
var _motion: Tween
var _down: bool = false


## [param form] là hình tiến hóa đang có; biên bản trận không ghi hình lúc đánh.
static func dragon(portrait: BattleState.Portrait, form: String = "", genes: Dictionary[String, String] = {}) -> BattleActor:
	var actor: BattleActor = BattleActor.new()
	actor._dragon = DragonModel.new(portrait.species_id, portrait.age, form, genes)
	actor._dragon.scale *= DRAGON_SCALE
	actor.height = actor._dragon.height * DRAGON_SCALE
	actor.element = portrait.element
	actor._rig.add_child(actor._dragon)
	return actor


static func foe(enemy: PveCatalog.Enemy) -> BattleActor:
	var actor: BattleActor = BattleActor.new()
	actor._enemy = EnemyModel.new(enemy)
	actor.height = actor._enemy.height
	actor.element = enemy.element
	actor._rig.add_child(actor._enemy)
	return actor


func _init() -> void:
	add_child(_rig)


func face(point: Vector3) -> void:
	var way: Vector3 = point - position
	rotation.y = atan2(way.x, way.z)


func center() -> Vector3:
	return position + Vector3(0, height * 0.5, 0)


## Nhào về phía trước, chạm sau [param seconds] giây rồi lùi về chỗ.
func strike(seconds: float) -> void:
	if not _can_move():
		return
	_play(&"attack", 0.5 / seconds)
	_motion = create_tween()
	_motion.tween_property(_rig, "position:z", -0.18, seconds * 0.4).set_ease(Tween.EASE_OUT).set_trans(Tween.TRANS_QUAD)
	_motion.tween_property(_rig, "position:z", 0.75, seconds * 0.6).set_ease(Tween.EASE_IN).set_trans(Tween.TRANS_QUAD)
	_motion.tween_property(_rig, "position:z", 0.0, seconds * 0.7).set_ease(Tween.EASE_OUT).set_trans(Tween.TRANS_QUAD)


func flinch(seconds: float) -> void:
	if not _can_move():
		return
	_play(&"hit", 0.3 / seconds)
	_motion = create_tween()
	_motion.tween_property(_rig, "position:z", -0.28, seconds * 0.35).set_ease(Tween.EASE_OUT).set_trans(Tween.TRANS_QUAD)
	_motion.tween_property(_rig, "position:z", 0.0, seconds * 0.65)


func rise(seconds: float) -> void:
	if not _can_move():
		return
	_motion = create_tween()
	_motion.tween_property(_rig, "position:y", 0.35, seconds * 0.5).set_ease(Tween.EASE_OUT).set_trans(Tween.TRANS_QUAD)
	_motion.tween_property(_rig, "position:y", 0.0, seconds * 0.5).set_ease(Tween.EASE_IN).set_trans(Tween.TRANS_QUAD)


func fall() -> void:
	if _down:
		return
	_down = true
	if _motion != null:
		_motion.kill()
	_rig.position = Vector3.ZERO
	_play(&"defeat")


func _can_move() -> bool:
	if _down or Settings.reduced_motion:
		return false
	if _motion != null:
		_motion.kill()
		_rig.position = Vector3.ZERO
	return true


## [param rate] khớp lúc chạm đòn của clip rồng với nhịp phát lại.
func _play(clip: StringName, rate: float = 1.0) -> void:
	if _dragon != null:
		_dragon.play(clip, rate)
	else:
		_enemy.play(clip)
