class_name DragonSpirit
extends SkeletonModifier3D
## Lớp chuyển động sống đặt chồng lên clip (AN03 §4): đầu dõi theo điều nó để ý, đuôi và cánh trễ nhịp theo thân,
## người nghiêng vào khúc cua. Tư thế của clip không bị sửa; tắt lớp này thì rồng diễn đúng như clip.

## Nhiều nhất chừng này con gần camera nhất được tính, ở mức đồ họa cao; mức vừa thì một nửa.
const CROWD: int = 10
## Quá xa camera thì không ai nhận ra nữa.
const FAR: float = 70.0
const CHECK_EVERY: float = 0.5
## Giới hạn ngoái đầu (độ): sang bên, lên và xuống.
const SIDE: float = 38.0
const UP: float = 22.0
const DOWN: float = 18.0
## Cổ gánh chừng này, đầu gánh phần còn lại.
const NECK_SHARE: float = 0.4
## Clip nào còn chừa chỗ cho đầu nhìn quanh; không có trong bảng thì đầu theo hẳn clip.
const ATTENTION: Dictionary[StringName, float] = {
	&"idle": 1.0, &"idle_restless": 0.8, &"idle_lazy": 0.7, &"idle_sit": 0.9, &"walk": 0.7, &"walk_young": 0.8, &"walk_tired": 0.3, &"work": 0.25, &"happy": 0.4, &"guard": 0.7, &"fly": 0.5, &"breathe": 0.35, &"attack": 0.2, &"hit": 0.15,
}
## Clip mà đuôi, cánh đang buông hẳn.
const LIMP: PackedStringArray = ["sleep", "sleep_left", "sleep_right", "defeat"]
## Dịch chuyển nhanh hơn mức này (m/s) là bị đặt sang chỗ khác, không phải chạy.
const JUMP: float = 60.0

static var _all: Array[DragonSpirit] = []

## Rồng tự ngó quanh khi không có gì để nhìn. Trong trận thì tắt.
var curious: bool = true
## Dáng ngó quanh nhanh chậm theo tính cách.
var pep: float = 1.0
var _model: Node3D
var _player: AnimationPlayer
var _wanted: bool = false
## Quãng tới camera ở lần xét gần nhất; các con khác so với số này, khỏi đo lại cả đàn.
var _near: float = INF
var _neck: PackedInt32Array = []
var _head: int
## Eo và ngực, để cả lưng cong vào khúc cua.
var _back: PackedInt32Array = []
var _curve: float = 0.0
var _tail: PackedInt32Array = []
var _wings: PackedInt32Array = []
var _tips: PackedInt32Array = []
## Hai tai (vây má) và mào: trễ theo đầu, vểnh khi có gì đáng nhìn, thỉnh thoảng giật một cái.
var _ears: PackedInt32Array = []
var _crest: int = -1
var _root: int
var _base: int
## Điều đang để ý: một chỗ, hoặc một vật có thể đang đi.
var _point: Vector3
var _subject: WeakRef
var _until: float = 0.0
var _next: float = 0.0
var _aim: Vector2
var _tip: float = 0.0
var _gaze: Vector3
var _gaze_speed: Vector3
var _share: float = 0.0
var _seen: Transform3D
var _fresh: bool = true
var _speed: Vector3
var _spin: float = 0.0
var _lean: Vector2
var _lift: float = 0.0
## Mỗi đốt đuôi là một lò xo: góc và tốc độ (quay, ngẩng).
var _sway: PackedVector2Array = []
var _sway_speed: PackedVector2Array = []
var _wing: float = 0.0
var _wing_speed: float = 0.0
## Chót cánh chạy theo gốc cánh.
var _tip_lag: float = 0.0
var _tip_speed: float = 0.0
## Tai: (ngẩng, quay) và tốc độ.
var _ear: Vector2
var _ear_speed: Vector2
var _perk: float = 0.0
## Bên tai đang giật (0, 1), còn bao lâu, và bao lâu nữa mới giật.
var _flick_side: int = 0
var _flick: float = 0.0
var _flick_next: float = 1.5


func _init(model: Node3D, skeleton: Skeleton3D, player: AnimationPlayer) -> void:
	name = "Spirit"
	active = false
	_model = model
	_player = player
	_head = skeleton.find_bone("head")
	_root = skeleton.find_bone("root")
	_base = skeleton.find_bone("pelvis")
	var coil: bool = _base < 0
	if coil:
		_base = skeleton.find_bone("spine_04")
	for title: String in ["spine_02", "spine_01"] if coil else ["neck_01", "neck_02"]:
		_neck.append(skeleton.find_bone(title))
	for title: String in [] if coil else ["waist", "chest"]:
		var bone: int = skeleton.find_bone(title)
		if bone >= 0:
			_back.append(bone)
	for i: int in range(9, 15) if coil else range(1, 7):
		var bone: int = skeleton.find_bone(("spine_%02d" if coil else "tail_%02d") % i)
		if bone >= 0:
			_tail.append(bone)
	for title: String in ["wing_l_upper", "wing_r_upper"]:
		var bone: int = skeleton.find_bone(title)
		if bone >= 0:
			_wings.append(bone)
	for title: String in ["wing_l_tip", "wing_r_tip"]:
		var bone: int = skeleton.find_bone(title)
		if bone >= 0:
			_tips.append(bone)
	for title: String in ["ear_left", "ear_right"]:
		var bone: int = skeleton.find_bone(title)
		if bone >= 0:
			_ears.append(bone)
	_crest = skeleton.find_bone("crest")
	_sway.resize(_tail.size())
	_sway_speed.resize(_tail.size())
	_next = randf_range(0.5, 2.5)
	var timer: Timer = Timer.new()
	timer.wait_time = CHECK_EVERY
	timer.timeout.connect(_choose)
	timer.autostart = true
	add_child(timer)


func _enter_tree() -> void:
	_all.append(self)


func _exit_tree() -> void:
	_all.erase(self)


## Bật khi rồng đang chuyển động bình thường, tắt khi giảm chuyển động hoặc chụp ảnh.
func set_alive(alive: bool) -> void:
	_wanted = alive
	_choose()


## Nhìn về [param point] trong [param seconds] giây; điểm sau lưng thì chỉ ngoái hết cỡ.
func look_at_point(point: Vector3, seconds: float) -> void:
	_point = point
	_subject = null
	_until = seconds


## Nhìn theo một vật; [param above] là chỗ nhìn so với gốc của nó.
func look_at_node(subject: Node3D, above: Vector3, seconds: float) -> void:
	_point = above
	_subject = weakref(subject)
	_until = seconds


func look_away() -> void:
	_until = 0.0
	_next = 0.4


## Chỉ những con gần camera nhất và đang trong khung hình mới tốn công tính.
func _choose() -> void:
	var level: String = PaceKeeper.level(Settings.quality, PaceKeeper.memory())
	var on: bool = _wanted and is_inside_tree() and level != PaceKeeper.LOW
	_near = _away(get_viewport().get_camera_3d()) if on else INF
	if on:
		on = _near < FAR
		if on:
			var closer: int = 0
			for other: DragonSpirit in _all:
				if other != self and other._near < _near and other.get_viewport() == get_viewport():
					closer += 1
			on = closer < (CROWD if level == PaceKeeper.HIGH else CROWD / 2)
	if on and not active:
		_fresh = true
	elif active and not on and _model is DragonModel:
		(_model as DragonModel).gaze = Vector2.ZERO
	active = on


func _away(camera: Camera3D) -> float:
	if camera == null or not _model.is_visible_in_tree():
		return INF
	var middle: Vector3 = _model.global_position + Vector3.UP * 0.5
	if not camera.is_position_in_frustum(middle):
		return INF
	return camera.global_position.distance_to(middle)


func _process_modification_with_delta(delta: float) -> void:
	var skeleton: Skeleton3D = get_skeleton()
	if skeleton == null or delta <= 0.0:
		return
	# Khung hình bị khựng thì lò xo vẫn phải ổn định.
	var step: float = minf(delta, 0.05)
	var clip: StringName = StringName(_player.current_animation)
	_feel(skeleton, step, delta)
	_look(skeleton, step, ATTENTION.get(clip, 0.0) as float)
	_drag(skeleton, step, 0.0 if LIMP.has(clip) else 1.0)
	_listen(skeleton, step, ATTENTION.get(clip, 0.3) as float)


## Đo thân đang xoay, tăng tốc và nhún ra sao so với khung trước.
func _feel(skeleton: Skeleton3D, step: float, delta: float) -> void:
	var now: Transform3D = _model.global_transform
	var lift: float = skeleton.get_bone_pose_position(_base).y
	if _fresh or (now.origin - _seen.origin).length() > JUMP * delta:
		_fresh = false
		_seen = now
		_speed = Vector3.ZERO
		_spin = 0.0
		_curve = 0.0
		_lean = Vector2.ZERO
		_lift = lift
		return
	var facing: Vector3 = now.basis.z
	var before: Vector3 = _seen.basis.z
	var spin: float = angle_difference(atan2(before.x, before.z), atan2(facing.x, facing.z)) / delta
	var speed: Vector3 = now.basis.orthonormalized().inverse() * ((now.origin - _seen.origin) / delta)
	# Tween xoay và dời đột ngột; lọc nhẹ để không giật.
	var blend: float = 1.0 - exp(-14.0 * step)
	var push: Vector3 = (speed - _speed) * blend
	_speed += push
	_spin += (clampf(spin, -7.0, 7.0) - _spin) * blend
	var bounce: float = (lift - _lift) / delta
	_lift = lift
	_seen = now
	# Nghiêng vào khúc cua, chúi tới lúc tăng tốc, ngả ra lúc phanh.
	var want: Vector2 = Vector2(clampf(_spin * (0.6 + minf(_speed.z, 2.0)) * 1.6, -6.0, 6.0), clampf(push.z / step * -0.7, -5.0, 5.0))
	_lean = _lean.lerp(want, 1.0 - exp(-7.0 * step))
	skeleton.set_bone_pose_rotation(_root, skeleton.get_bone_pose_rotation(_root) * _turn(_lean.y, 0.0, -_lean.x))
	# Vai rẽ trước, hông theo sau: lưng cong vào phía đang quay.
	_curve += (clampf(_spin * 6.0, -20.0, 20.0) - _curve) * (1.0 - exp(-9.0 * step))
	for bone: int in _back:
		skeleton.set_bone_pose_rotation(bone, _turn(0.0, _curve / _back.size(), 0.0) * skeleton.get_bone_pose_rotation(bone))
	_pull(step, bounce, push.z / step)


## Lò xo của đuôi và cánh: thân xoay sang trái thì đuôi còn ở lại bên phải, thân nhún thì đuôi trễ nửa nhịp.
func _pull(step: float, bounce: float, thrust: float) -> void:
	var lead: Vector2 = Vector2(clampf(-_spin * 11.0 - _speed.x * 10.0, -34.0, 34.0), clampf(bounce * -22.0 - thrust * 0.8, -16.0, 16.0))
	for i: int in _tail.size():
		# Đốt sau chạy theo đốt trước, mềm dần về phía chót.
		var stiff: float = 13.0 - 1.6 * minf(i, 4)
		_sway_speed[i] += ((lead - _sway[i]) * stiff * stiff - _sway_speed[i] * 2.0 * 0.42 * stiff) * step
		_sway[i] += _sway_speed[i] * step
		lead = _sway[i]
	if not _wings.is_empty():
		var goal: float = clampf(bounce * -30.0 + absf(_spin) * 3.0, -16.0, 20.0)
		_wing_speed += ((goal - _wing) * 196.0 - _wing_speed * 2.0 * 0.5 * 14.0) * step
		_wing += _wing_speed * step
		# Mềm hơn gốc cánh nên quá đà nhiều hơn.
		_tip_speed += ((_wing * 1.5 - _tip_lag) * 100.0 - _tip_speed * 2.0 * 0.3 * 10.0) * step
		_tip_lag += _tip_speed * step
	# Đầu ngoái sang trái thì chót tai còn ở lại bên phải; thân rơi xuống thì tai hất lên.
	var ear: Vector2 = Vector2(clampf(bounce * -34.0 - _gaze_speed.y * 0.09 - thrust * 1.2, -26.0, 26.0), clampf(_spin * -8.0 - _gaze_speed.x * 0.09, -24.0, 24.0))
	_ear_speed += ((ear - _ear) * 324.0 - _ear_speed * 2.0 * 0.32 * 18.0) * step
	_ear += _ear_speed * step


func _drag(skeleton: Skeleton3D, _step: float, share: float) -> void:
	if share <= 0.0:
		return
	var part: float = 2.0 / _tail.size()
	for i: int in _tail.size():
		var bone: int = _tail[i]
		skeleton.set_bone_pose_rotation(bone, skeleton.get_bone_pose_rotation(bone) * _turn(-_sway[i].y * part, _sway[i].x * part, 0.0))
	for i: int in _wings.size():
		skeleton.set_bone_pose_rotation(_wings[i], skeleton.get_bone_pose_rotation(_wings[i]) * _turn(0.0, 0.0, _wing if i == 0 else -_wing))
	for i: int in _tips.size():
		skeleton.set_bone_pose_rotation(_tips[i], skeleton.get_bone_pose_rotation(_tips[i]) * _turn(0.0, 0.0, _tip_lag if i == 0 else -_tip_lag))


## Tai vểnh về phía đang nhìn, trễ theo đầu, và giật lẻ từng bên.
func _listen(skeleton: Skeleton3D, step: float, attention: float) -> void:
	var keen: float = attention if _until > 0.0 else 0.35 * attention * clampf(_aim.length() / 20.0, 0.0, 1.0)
	_perk += (keen * 16.0 - _perk) * (1.0 - exp(-10.0 * step))
	_flick_next -= step * pep
	if _flick_next <= 0.0:
		_flick = 1.0
		_flick_side = randi() % 2
		# Hay giật hai cái liền nhau.
		_flick_next = 0.22 if randf() < 0.4 else randf_range(1.8, 6.0)
	_flick = move_toward(_flick, 0.0, step * 6.0)
	for i: int in _ears.size():
		var side: float = 1.0 if i == 0 else -1.0
		var lift: float = _perk - (28.0 * sin(PI * _flick) if i == _flick_side else 0.0)
		skeleton.set_bone_pose_rotation(_ears[i], skeleton.get_bone_pose_rotation(_ears[i]) * _turn(_ear.x - lift, _ear.y + side * lift * 0.7, side * lift * 0.5))
	if _crest >= 0:
		skeleton.set_bone_pose_rotation(_crest, skeleton.get_bone_pose_rotation(_crest) * _turn(_ear.x - _perk, _ear.y, 0.0))


## Mắt chọn chỗ mới thì đầu bật nhanh tới đó rồi đứng lại nhìn, không trôi đều đều.
func _look(skeleton: Skeleton3D, step: float, attention: float) -> void:
	_share = move_toward(_share, attention, step * 3.0)
	if _until > 0.0:
		_until -= step
		var spot: Vector3 = _point
		if _subject != null:
			var subject: Node3D = _subject.get_ref()
			if subject == null or not subject.is_inside_tree():
				_until = 0.0
				return
			spot += subject.global_position
		_aim = _angles(skeleton, spot)
		_tip = lerpf(_tip, _aim.x * 0.15, 1.0 - exp(-4.0 * step))
		_next = 0.5
	else:
		_next -= step * pep
		if _next <= 0.0:
			_wonder()
	# Đầu dẫn trước thân khi rẽ.
	var goal: Vector3 = Vector3(clampf(_aim.x + _spin * 7.0, -SIDE, SIDE), _aim.y, _tip) * _share
	const QUICK: float = 11.0
	_gaze_speed += ((goal - _gaze) * QUICK * QUICK - _gaze_speed * 2.0 * 0.82 * QUICK) * step
	_gaze += _gaze_speed * step
	if _model is DragonModel:
		# Mắt tới trước đầu, rồi về giữa khi đầu theo kịp. Bên trái của rồng là bên phải của người nhìn.
		(_model as DragonModel).gaze = Vector2((goal.x - _gaze.x) / 18.0, (goal.y - _gaze.y) / 14.0).limit_length(1.0)
	for bone: int in _neck:
		var part: float = NECK_SHARE / _neck.size()
		skeleton.set_bone_pose_rotation(bone, _turn(_gaze.y * part, _gaze.x * part, 0.0) * skeleton.get_bone_pose_rotation(bone))
	skeleton.set_bone_pose_rotation(_head, _turn(_gaze.y * (1.0 - NECK_SHARE), _gaze.x * (1.0 - NECK_SHARE), 0.0) * skeleton.get_bone_pose_rotation(_head) * _turn(0.0, 0.0, _gaze.z))


## Tự ngó quanh: phần lớn là liếc ngắn, thỉnh thoảng nhìn lâu hoặc nghiêng đầu, rồi lại nhìn thẳng.
func _wonder() -> void:
	if not curious or _aim.length() > 8.0 and randf() < 0.55:
		_aim = Vector2.ZERO
		_tip = 0.0
		_next = randf_range(1.5, 4.5)
		return
	var side: float = -signf(_aim.x) if absf(_aim.x) > 8.0 else [-1.0, 1.0].pick_random()
	_aim = Vector2(side * randf_range(12.0, 32.0), randf_range(-8.0, 14.0))
	_tip = randf_range(-14.0, 14.0) if randf() < 0.35 else side * -3.0
	_next = randf_range(0.6, 1.4) if randf() < 0.5 else randf_range(1.6, 3.2)


## Góc (trái, lên) từ đầu tới [param point] so với hướng thân.
func _angles(skeleton: Skeleton3D, point: Vector3) -> Vector2:
	var eye: Vector3 = skeleton.get_bone_global_rest(_head).origin
	var way: Vector3 = skeleton.global_transform.affine_inverse() * point - eye
	var flat: float = Vector2(way.x, way.z).length()
	return Vector2(clampf(rad_to_deg(atan2(way.x, way.z)), -SIDE, SIDE), clampf(rad_to_deg(atan2(way.y, flat)), -DOWN, UP))


## Cùng quy ước với dragon_clips.gd: (ngẩng, quay trái, nghiêng phải) tính bằng độ.
static func _turn(pitch: float, yaw: float, roll: float) -> Quaternion:
	return Quaternion.from_euler(Vector3(-deg_to_rad(pitch), deg_to_rad(yaw), deg_to_rad(roll)))
