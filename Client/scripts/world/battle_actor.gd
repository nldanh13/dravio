class_name BattleActor
extends Node3D
## Một đơn vị trên sân: có chỗ đứng cố định, lao tới khi đánh gần rồi về chỗ, giật nhẹ và lóe sáng khi trúng.
## Hình bên trong tự lo dáng gục.

## Rồng trưởng thành thu nhỏ cho cân với quái và để năm con đứng thoáng trên sân.
const DRAGON_SCALE: float = 0.64
const FOE_SCALE: float = 0.88
## Đội địch đứng bên phải nhìn sang trái: xoay thân về phía camera thêm chừng này độ cho thấy mặt.
const FOE_TURN: float = 35.0
## Thân, tính cả cánh và đuôi, chiếm nhiều nhất chừng này của ô đang đứng.
const FILL: float = 0.92
const TURN_SECONDS: float = 0.12
const FLASH_SECONDS: float = 0.16
const AFTERGLOW_SECONDS: float = 0.9
## Khựng của người trúng kỹ năng (GAME_FEEL_SPECS §2).
const HIT_STOP: float = 0.04
## Không lóe sáng quá ba lần mỗi giây (D21-Detail §8).
const FLASH_GAP_MS: int = 350

const AURA: Shader = preload("res://shaders/battle_aura.gdshader")

var height: float = 1.0
## Hộp bao thân ở dáng nghỉ trong hệ tọa độ của đơn vị, gồm cả đuôi, chân và cánh.
var body_bounds: AABB
var element: String = ""
## Đòn thường bắn từ xa thay vì lao tới.
var ranged: bool = false
var _rig: Node3D = Node3D.new()
var _dragon: DragonModel
var _enemy: EnemyModel
var _motion: Tween
var _turn: Tween
## Các mảnh thân và lớp phủ sẵn có của chúng.
var _skins: Dictionary[MeshInstance3D, Material] = {}
var _aura: ShaderMaterial
var _glow: Tween
var _nose: float
var _length: float
var _flashed_ms: int = -FLASH_GAP_MS
var _down: bool = false
var _striking: bool = false


## [param form] là hình tiến hóa đang có; biên bản trận không ghi hình lúc đánh.
static func dragon(portrait: BattleState.Portrait, form: String = "", genes: Dictionary[String, String] = {}) -> BattleActor:
	var actor: BattleActor = BattleActor.new()
	actor._dragon = DragonModel.new(portrait.species_id, portrait.age, form, genes)
	# Cả sân dùng chung vệt bóng của BattleShades.
	actor._dragon.lift_off()
	actor.height = actor._dragon.height * actor._settle(actor._dragon, DRAGON_SCALE)
	actor.element = portrait.element
	# Vào trận thì chỉ nhìn đối thủ, không ngó nghiêng.
	actor._dragon.spirit().curious = false
	actor._dragon.rest = &"guard"
	actor._dragon.calm = randf_range(1.05, 1.25)
	actor._rig.add_child(actor._dragon)
	# Cùng chiều cao nhưng độ dài đuôi và sải cánh khác nhau. Bỏ qua bóng dưới chân.
	var body := actor._dragon.find_child("Body", true, false) as MeshInstance3D
	actor._measure(body)
	var species := Catalog.p1().species(portrait.species_id)
	if species != null:
		actor._allow_idle_motion(body, species.family)
	return actor


## Chừa tầm quét một lần khi vào trận để camera không chạy theo từng nhịp.
func _allow_idle_motion(body: MeshInstance3D, family: String) -> void:
	var skeleton := body.get_parent() as Skeleton3D
	# Sân chưa vào cây. Dùng độ dài từ khớp sừng đến đỉnh như khi căn ảnh chân dung.
	var horns := skeleton.find_bone("horns")
	if body.has_meta("hand_painted") and horns >= 0:
		var top := body.mesh.get_aabb().end.y
		var length := maxf(0.0, top - skeleton.get_bone_global_rest(horns).origin.y)
		var growth := maxf(0.0, skeleton.get_bone_pose_scale(horns).y - 1.0)
		if top > 0:
			body_bounds = body_bounds.expand(body_bounds.end + Vector3.UP * height * growth * length / top)
	if family == "FAM_006":
		# Đuôi Hải long quét sang trái thêm tới 26% chiều cao trong idle.
		body_bounds = body_bounds.expand(body_bounds.position + Vector3.LEFT * height * 0.28)
	elif family == "FAM_002" or family == "FAM_005":
		# Vũ long vượt mép trên khoảng 4% chiều cao ở giữa nhịp.
		# Hộp bao của lưới gốc chưa tính phần cánh dài thêm do tỷ lệ xương.
		var span := 1.0
		for joint: String in ["wing_l_upper", "wing_r_upper"]:
			var wing := skeleton.find_bone(joint)
			if wing >= 0:
				span = maxf(span, skeleton.get_bone_pose_scale(wing).x)
		var lift := 0.05 if family == "FAM_005" else 0.0
		body_bounds = body_bounds.expand(body_bounds.end + Vector3.UP * height * (lift + span - 1.0))


static func foe(enemy: PveCatalog.Enemy) -> BattleActor:
	var actor: BattleActor = BattleActor.new()
	actor._enemy = EnemyModel.new(enemy)
	actor._enemy.rotation_degrees.y = FOE_TURN
	actor.height = actor._enemy.height * actor._settle(actor._enemy, FOE_SCALE)
	var body := actor._enemy.get_node("Body") as MeshInstance3D
	actor.element = enemy.element
	actor.ranged = enemy.ranged
	actor._rig.add_child(actor._enemy)
	actor._measure(body)
	return actor


## Sân chưa vào cây nên tính theo biến đổi cục bộ, chỉ một lần khi dựng đội hình.
func _measure(body: MeshInstance3D) -> void:
	var local := body.transform
	var parent := body.get_parent() as Node3D
	while parent != self:
		local = parent.transform * local
		parent = parent.get_parent() as Node3D
	body_bounds = local * body.get_aabb()


func _init() -> void:
	add_child(_rig)


## Thu [param model] theo [param most], hoặc nhỏ hơn nữa cho vừa ô, rồi dời để thân nằm giữa ô. Trả về phần đã thu.
func _settle(model: Node3D, most: float) -> float:
	var box: AABB = Transform3D(model.basis, Vector3.ZERO) * (model.find_child("Body", true, false) as MeshInstance3D).mesh.get_aabb()
	# Thân quay ngang sân: mặt nhìn dọc theo chiều dài của ô.
	var room: Vector2 = BattleReplay.CELL * FILL
	var part: float = minf(most, minf(room.x / box.size.z, room.y / box.size.x))
	model.scale *= part
	var middle: Vector3 = box.get_center() * part
	model.position = Vector3(-middle.x, 0, -middle.z)
	return part


## Ngoái theo trận đấu mà không quay người: đồng đội ra đòn thì cả đội nhìn theo.
func watch(point: Vector3, seconds: float) -> void:
	if _dragon != null and is_inside_tree() and not _down and not Settings.reduced_motion:
		_look_at(point, seconds)


func _look_at(point: Vector3, seconds: float) -> void:
	_dragon.spirit().look_at_point((get_parent() as Node3D).to_global(point) + Vector3.UP * height * 0.6, seconds)


func face(point: Vector3) -> void:
	if _dragon != null and is_inside_tree():
		_look_at(point, 1.5)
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


## Bề ngang và bề dài của vệt bóng dưới chân; bằng 0 khi quái đã tan biến.
func footprint() -> Vector2:
	if _dragon != null:
		return SoftShades.footprint(_dragon)
	return _enemy.footprint() if _enemy.visible else Vector2.ZERO


## Đang rời mặt đất bao nhiêu mét.
func lifted() -> float:
	return _rig.position.y + _model().position.y


## Hướng thân, tính cả phần quái xoay về phía camera.
func heading() -> float:
	return rotation.y + _model().rotation.y


func center() -> Vector3:
	return ground() + Vector3(0, height * 0.5, 0)


## Miệng: phía trước mặt, gần đỉnh đầu.
func mouth() -> Vector3:
	return ground() + basis.z * height * 0.42 + Vector3(0, height * 0.68, 0)


## Miệng ở đúng dáng đang diễn, để hơi thở và đạn bay ra từ đó. [method mouth] là chỗ cố định cho HUD.
func muzzle() -> Vector3:
	return transform * _rig.transform * _dragon.muzzle() if _dragon != null else mouth()


## Lao tới trước [param reach] mét, chạm sau [param seconds] giây rồi về chỗ. [param hold] là khoảng khựng lúc chạm.
## [param sustain] là thời gian giữ nguyên thế vươn tới sau khi chạm, dùng cho hơi thở: luồng còn phun thì đầu còn hướng về địch.
## Thân thu lại khi lấy đà, vươn dài khi lao. Đòn mới nối tiếp từ dáng đang có, không giật về chỗ cũ.
func strike(seconds: float, reach: float, hold: float = 0.0, sustain: float = 0.0) -> void:
	if not _can_move():
		return
	_striking = true
	# Đòn bắn từ xa phun từ miệng; cả hai clip đều chạm ở 0,5 s.
	_play(&"attack" if _dragon == null or reach > 0.5 else &"breathe", 0.5 / seconds)
	_motion = create_tween()
	_ease(Vector3(0, 0, -0.26), Vector3(1.05, 0.92, 0.95), seconds * 0.45, Tween.EASE_OUT, Tween.TRANS_CUBIC)
	_ease(Vector3(0, 0, reach), Vector3(0.96, 1.0, 1.1), seconds * 0.55, Tween.EASE_IN, Tween.TRANS_CUBIC)
	if reach > 1.5:
		_motion.parallel().tween_method(_hop, 0.0, 1.0, seconds * 0.55)
	if hold > 0.0:
		_motion.tween_interval(hold)
	if sustain > 0.0:
		# Phản lực của luồng phun: thân rung và bị đẩy lùi dần.
		_motion.tween_callback(_slow.bind(0.06))
		_motion.tween_method(func(t: float) -> void: _rig.position = Vector3(sin(t * 61.0) * 0.012, 0, reach * (1.0 - 0.35 * t) + sin(t * 47.0) * 0.02), 0.0, 1.0, sustain)
		_motion.tween_callback(_slow.bind(1.0))
	_ease(Vector3(0, 0, reach * 0.92), Vector3(1.05, 0.95, 0.96), seconds * 0.15, Tween.EASE_OUT, Tween.TRANS_QUAD)
	_ease(Vector3.ZERO, Vector3.ONE, seconds * 0.85, Tween.EASE_IN_OUT, Tween.TRANS_SINE)
	_motion.tween_callback(func() -> void: _striking = false)


## Một chặng chuyển động: cùng lúc đổi chỗ và dáng của thân.
func _ease(to: Vector3, form: Vector3, seconds: float, easing: Tween.EaseType, curve: Tween.TransitionType) -> void:
	_motion.tween_property(_rig, "position", to, seconds).set_ease(easing).set_trans(curve)
	_motion.parallel().tween_property(_rig, "scale", form, seconds).set_ease(easing).set_trans(curve)


func _hop(t: float) -> void:
	_model().position.y = sin(t * PI) * 0.45


func _model() -> Node3D:
	return _dragon if _dragon != null else _enemy


## [param blow] là nguyên tố của đòn vừa trúng; [param soaked] thì ánh của nó còn vương trên thân một lúc.
## [param press] là thời gian còn bị luồng phun ép: lùi dần và run, hết luồng mới gượng về chỗ.
func flinch(seconds: float, strength: float = 1.0, blow: FxLibrary.Style = null, soaked: bool = false, press: float = 0.0) -> void:
	if blow != null:
		flash(blow.core, blow.color if soaked else Color.TRANSPARENT)
	else:
		flash()
	# Đang ra đòn thì không bị kéo về giữa chừng.
	if _striking:
		return
	if not _can_move():
		return
	_play(&"hit", 0.3 / seconds)
	_motion = create_tween()
	var back: float = -(0.34 if soaked else 0.3) * strength
	# Bật ra thật nhanh, khựng một nhịp, rồi về chậm: lúc về mới là lúc thấy đau.
	_ease(Vector3(0, 0, back), Vector3(1.08, 0.9, 0.92), minf(0.07, seconds * 0.3), Tween.EASE_OUT, Tween.TRANS_CUBIC)
	if soaked:
		_motion.tween_callback(_slow.bind(0.05))
		_motion.tween_method(func(t: float) -> void: _rig.position = Vector3(sin(t * 70.0) * 0.05 * (1.0 - 0.5 * t), 0, back * (1.0 + 0.5 * t)), 0.0, 1.0, maxf(press, HIT_STOP))
		_motion.tween_callback(_slow.bind(1.0))
	_ease(Vector3.ZERO, Vector3.ONE, seconds * 1.1, Tween.EASE_IN_OUT, Tween.TRANS_SINE)


## Ghìm clip đang diễn còn [param rate] tốc độ; 1 là chạy lại như thường.
func _slow(rate: float) -> void:
	if _dragon != null and _dragon.clips().is_playing():
		_dragon.clips().speed_scale = rate


## Né sang bên.
func dodge(seconds: float) -> void:
	if not _can_move():
		return
	_motion = create_tween()
	_ease(Vector3(0.75, 0, -0.15), Vector3(0.95, 1.05, 1.0), seconds * 0.4, Tween.EASE_OUT, Tween.TRANS_CUBIC)
	_ease(Vector3.ZERO, Vector3.ONE, seconds * 0.9, Tween.EASE_IN_OUT, Tween.TRANS_SINE)


## Viền thân lóe [param light] trong chốc lát.
## [param after] là màu còn vương lại rồi nhạt dần, trong suốt thì thôi.
func flash(light: Color = Color.WHITE, after: Color = Color.TRANSPARENT) -> void:
	var now: int = Time.get_ticks_msec()
	if _down or Settings.reduced_motion or now - _flashed_ms < FLASH_GAP_MS:
		return
	_flashed_ms = now
	_wear_aura(light, 0.3)
	_aura.set_shader_parameter(&"front", 100.0)
	_glow = create_tween()
	_glow.tween_method(_shine, 0.9, 0.0, FLASH_SECONDS)
	if after.a > 0.0:
		_glow.tween_callback(func() -> void: _aura.set_shader_parameter(&"tint", after))
		_glow.tween_method(_shine, 0.75, 0.0, AFTERGLOW_SECONDS).set_ease(Tween.EASE_IN_OUT).set_trans(Tween.TRANS_SINE)
	_glow.tween_callback(_undress)


## Lấy đà ra chiêu: ánh sáng của [param kind] chạy từ đuôi dọc thân lên miệng trong [param seconds] giây rồi tắt.
func kindle(kind: FxLibrary.Style, seconds: float) -> void:
	if _down or Settings.reduced_motion:
		return
	_wear_aura(kind.color.lerp(kind.core, 0.35), 0.35)
	_shine(0.8)
	_aura.set_shader_parameter(&"trail", _length * 0.6)
	_glow = create_tween()
	_glow.tween_method(func(z: float) -> void: _aura.set_shader_parameter(&"front", z), _nose - _length, _nose, seconds).set_ease(Tween.EASE_IN).set_trans(Tween.TRANS_SINE)
	_glow.tween_method(_shine, 0.8, 0.0, seconds * 0.5)
	_glow.tween_callback(_undress)


func _shine(power: float) -> void:
	_aura.set_shader_parameter(&"power", power)


## Vẽ lớp phủ một lần lúc mở màn để máy dịch shader trước, không khựng ở đòn đầu tiên.
func warm_up() -> void:
	_wear_aura(Color.BLACK, 0.0)
	_shine(0.0)
	_glow = create_tween()
	_glow.tween_interval(0.2)
	_glow.tween_callback(_undress)


func _wear_aura(light: Color, even: float) -> void:
	if _glow != null:
		_glow.kill()
	if _aura == null:
		_aura = ShaderMaterial.new()
		_aura.shader = AURA
		for skin: MeshInstance3D in _rig.find_children("*", "MeshInstance3D", true, false):
			if not skin is TailFire:
				_skins[skin] = skin.material_overlay
		var body: MeshInstance3D = _model().find_child("Body", true, false)
		_nose = body.mesh.get_aabb().end.z
		_length = body.mesh.get_aabb().size.z
	_aura.set_shader_parameter(&"tint", light)
	_aura.set_shader_parameter(&"even", even)
	for skin: MeshInstance3D in _skins:
		skin.material_overlay = _aura


## Trả lại lớp da sống của dung nham, vân sét, đốm biển sâu.
func _undress() -> void:
	for skin: MeshInstance3D in _skins:
		skin.material_overlay = _skins[skin]


## Mở màn: rồng gầm thách thức, mỗi con lệch nhau [param delay] giây.
func challenge(delay: float) -> void:
	if _dragon == null or Settings.reduced_motion or not is_inside_tree():
		return
	var tween: Tween = create_tween()
	tween.tween_interval(maxf(delay, 0.01))
	tween.tween_callback(func() -> void:
		if not _down and not _striking:
			_play(&"reveal_roar", 1.35))


## Thắng trận thì nhảy mừng.
func cheer() -> void:
	if _down or Settings.reduced_motion:
		return
	if _dragon != null:
		_dragon.rest = &"idle"
		_play(&"happy")
	else:
		rise(0.6)


func rise(seconds: float) -> void:
	if not _can_move():
		return
	_motion = create_tween()
	_ease(Vector3(0, 0.38, 0), Vector3(0.95, 1.08, 0.95), seconds * 0.5, Tween.EASE_OUT, Tween.TRANS_CUBIC)
	_ease(Vector3.ZERO, Vector3.ONE, seconds * 0.5, Tween.EASE_IN, Tween.TRANS_QUAD)


func fall() -> void:
	if _down:
		return
	_down = true
	if _motion != null:
		_stop()
	if Settings.reduced_motion:
		_rig.transform = Transform3D.IDENTITY
	else:
		_motion = create_tween()
		_ease(Vector3.ZERO, Vector3.ONE, 0.25, Tween.EASE_OUT, Tween.TRANS_QUAD)
	_play(&"defeat")


func _can_move() -> bool:
	if _down or Settings.reduced_motion:
		return false
	if _motion != null:
		_stop()
	return true


## Ngắt chuyển động đang chạy mà giữ nguyên chỗ đang đứng, kể cả độ cao khi đang nhảy.
func _stop() -> void:
	_motion.kill()
	_slow(1.0)
	_striking = false
	_rig.position.y += _model().position.y
	_model().position.y = 0.0


## [param rate] khớp lúc chạm đòn của clip rồng với nhịp phát lại.
func _play(clip: StringName, rate: float = 1.0) -> void:
	if _dragon != null:
		_dragon.play(clip, rate)
	else:
		_enemy.play(clip)
