class_name BattleActor
extends Node3D
## Một đơn vị trên sân: có chỗ đứng cố định, lao tới khi đánh gần rồi về chỗ, giật nhẹ và lóe sáng khi trúng.
## Hình bên trong tự lo dáng gục.

## Rồng trưởng thành hơi nhỏ lại để năm con đứng vừa sân.
const DRAGON_SCALE: float = 0.85
const TURN_SECONDS: float = 0.12
const FLASH_SECONDS: float = 0.09
## Không lóe sáng quá ba lần mỗi giây (D21-Detail §8).
const FLASH_GAP_MS: int = 350

static var _flash: StandardMaterial3D

var height: float = 1.0
var element: String = ""
## Đòn thường bắn từ xa thay vì lao tới.
var ranged: bool = false
var _rig: Node3D = Node3D.new()
var _dragon: DragonModel
var _enemy: EnemyModel
var _motion: Tween
var _turn: Tween
var _skins: Array[Node] = []
var _flashed_ms: int = -FLASH_GAP_MS
var _down: bool = false


static func dragon(portrait: BattleState.Portrait) -> BattleActor:
	var actor: BattleActor = BattleActor.new()
	actor._dragon = DragonModel.new(portrait.species_id, portrait.age)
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
	actor.ranged = enemy.ranged
	actor._rig.add_child(actor._enemy)
	return actor


func _init() -> void:
	add_child(_rig)


func face(point: Vector3) -> void:
	var way: Vector3 = point - position
	var yaw: float = rotation.y + angle_difference(rotation.y, atan2(way.x, way.z))
	if _turn != null:
		_turn.kill()
	if Settings.reduced_motion:
		rotation.y = yaw
		return
	_turn = create_tween()
	_turn.tween_property(self, "rotation:y", yaw, TURN_SECONDS)


## Chỗ đang đứng dưới chân, kể cả khi đang lao tới.
func ground() -> Vector3:
	var at: Vector3 = position + basis * _rig.position
	return Vector3(at.x, 0, at.z)


func center() -> Vector3:
	return ground() + Vector3(0, height * 0.5, 0)


## Miệng: phía trước mặt, gần đỉnh đầu.
func mouth() -> Vector3:
	return ground() + basis.z * height * 0.42 + Vector3(0, height * 0.68, 0)


## Lao tới trước [param reach] mét, chạm sau [param seconds] giây rồi về chỗ. [param hold] là khoảng khựng lúc chạm.
func strike(seconds: float, reach: float, hold: float = 0.0) -> void:
	if not _can_move():
		return
	_play(&"attack", 0.5 / seconds)
	_motion = create_tween()
	_motion.tween_property(_rig, "position:z", -0.22, seconds * 0.4).set_ease(Tween.EASE_OUT).set_trans(Tween.TRANS_QUAD)
	_motion.tween_property(_rig, "position:z", reach, seconds * 0.6).set_ease(Tween.EASE_IN).set_trans(Tween.TRANS_CUBIC)
	if reach > 1.5:
		_motion.parallel().tween_method(_hop, 0.0, 1.0, seconds * 0.6)
	if hold > 0.0:
		_motion.tween_interval(hold)
	_motion.tween_property(_rig, "position:z", 0.0, seconds * 0.8).set_ease(Tween.EASE_IN_OUT).set_trans(Tween.TRANS_QUAD)


func _hop(t: float) -> void:
	_rig.position.y = sin(t * PI) * 0.45


func flinch(seconds: float, strength: float = 1.0) -> void:
	flash()
	# Đang ra đòn thì không bị kéo về giữa chừng.
	if _motion != null and _motion.is_running() and _rig.position.z > 0.3:
		return
	if not _can_move():
		return
	_play(&"hit", 0.3 / seconds)
	_motion = create_tween()
	_motion.tween_property(_rig, "position:z", -0.28 * strength, seconds * 0.35).set_ease(Tween.EASE_OUT).set_trans(Tween.TRANS_QUAD)
	_motion.tween_property(_rig, "position:z", 0.0, seconds * 0.65)


## Né sang bên.
func dodge(seconds: float) -> void:
	if not _can_move():
		return
	_motion = create_tween()
	_motion.tween_property(_rig, "position:x", 0.7, seconds * 0.35).set_ease(Tween.EASE_OUT).set_trans(Tween.TRANS_QUAD)
	_motion.tween_property(_rig, "position:x", 0.0, seconds * 0.65).set_ease(Tween.EASE_IN_OUT).set_trans(Tween.TRANS_QUAD)


## Phủ trắng nửa trong suốt trong chốc lát.
func flash() -> void:
	var now: int = Time.get_ticks_msec()
	if _down or Settings.reduced_motion or now - _flashed_ms < FLASH_GAP_MS:
		return
	_flashed_ms = now
	if _flash == null:
		_flash = StandardMaterial3D.new()
		_flash.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
		_flash.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
		_flash.albedo_color = Color(1, 1, 1, 0.35)
	if _skins.is_empty():
		_skins = _rig.find_children("*", "GeometryInstance3D", true, false)
	_wear(_flash)
	create_tween().tween_callback(_wear.bind(null)).set_delay(FLASH_SECONDS)


func _wear(material: Material) -> void:
	for skin: GeometryInstance3D in _skins:
		skin.material_overlay = material


## Thắng trận thì nhảy mừng.
func cheer() -> void:
	if _down or Settings.reduced_motion:
		return
	if _dragon != null:
		_play(&"happy")
	else:
		rise(0.6)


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
