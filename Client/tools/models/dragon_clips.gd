extends RefCounted
## Chuyển động của sáu bộ xương, theo nhịp và biên độ trong AN07-Dragon-Keyframes.
## Mỗi tư thế là một bảng xương -> (ngẩng, quay trái, nghiêng phải) tính bằng độ; đưa chân về trước cũng là ngẩng.
## Clip đời sống lấy thẳng từ animation_keyframes.json (AN11, AN12): sửa số thì sửa ở đó.

const Specs := preload("dragon_specs.gd")
const Import := preload("dragon_import.gd")
const RATE: float = 15.0
const FPS: float = 30.0

const LENGTHS: Dictionary[String, float] = {"idle": 3.0, "walk": 0.8, "eat": 0.8, "happy": 1.5, "attack": 1.0, "hit": 0.3, "defeat": 1.2, "sleep": 4.0, "work": 2.0}
const LOOPS: PackedStringArray = ["idle", "walk", "sleep", "work", "idle_restless", "idle_lazy", "walk_young", "walk_tired", "sleep_left", "sleep_right"]
const KEYFRAMES: String = "res://../GameData/GCD-1.0/animation_keyframes.json"
const FAMILY: PackedStringArray = ["QWL", "QWG", "HQD", "SRP", "FBP", "AQD"]
## Clip viết sẵn khung hình. beg_food là clip lặp nhưng ở đây chỉ xin một lượt rồi thôi.
const WRITTEN: PackedStringArray = ["nose_touch", "greet_bow", "parent_greet", "play_pounce", "play_dodge", "shy_turn", "beg_food", "yawn", "stretch", "look_sky", "evolve_pose", "idle_restless", "idle_lazy"]
## Clip cộng được trộn sẵn vào clip nền: tên mới -> (nền, phần cộng). Nằm tựa bên phải là soi gương của bên trái.
static var MIXED: Dictionary[String, PackedStringArray] = {"walk_young": ["walk", "follow_parent"], "walk_tired": ["walk", "exhausted_walk"], "sleep_left": ["sleep", "sleep_lean"], "sleep_right": ["sleep", "sleep_lean"]}
## Xương bộ rồng này không có thì phần thân gần nhất làm thay; hàm và bàn chân thì bỏ.
const STAND_INS: Dictionary[String, String] = {"spine_02": "chest", "spine_01": "chest", "neck_02": "neck_01"}
## Xương chỉ để kéo giãn theo gen, không chuyển động.
const STILL: PackedStringArray = ["root", "horns", "tip", "eyes", "lids"]
## Mắt nhắm: cặp mắt ép dẹt lùi vào trong đầu, vệt mi cong hiện ra. Mắt mở thì ngược lại.
const SHUT: Vector3 = Vector3(0.9, 0.05, 0.75)
const NO_LIDS: Vector3 = Vector3(0.05, 0.05, 0.05)
const WALK_CYCLE: PackedFloat32Array = [0.8, 1.0, 1.2, 1.2, 0.6, 1.0]

var _rig: Specs.Rig
var _pose: Dictionary[String, Vector3] = {}
var _lift: Vector3
var _bones: PackedStringArray
var _written: Dictionary[String, Dictionary] = {}
var _family: Dictionary


func library(rig: Specs.Rig, bones: PackedStringArray, base: Vector3) -> AnimationLibrary:
	_rig = rig
	_bones = bones
	var made: AnimationLibrary = AnimationLibrary.new()
	var data: Dictionary = JSON.parse_string(FileAccess.get_file_as_string(KEYFRAMES))["data"]
	_family = data["family"][FAMILY[rig]]
	for clip: Dictionary in data["clips"]:
		_written[clip["name"]] = clip
	for clip: String in Array(LENGTHS.keys()) + Array(WRITTEN) + Array(MIXED.keys()):
		made.add_animation(clip, _animation(clip, base))
	return made


func _animation(clip: String, base: Vector3) -> Animation:
	var length: float = _length(clip)
	var animation: Animation = Animation.new()
	animation.length = length
	animation.loop_mode = Animation.LOOP_LINEAR if LOOPS.has(clip) else Animation.LOOP_NONE
	# Ở 15 Hz đòn đánh bỏ qua mốc chạm 0,5 s giữa hai mẫu 7/15 và 8/15.
	var rate: float = FPS if Import.CLIPS.has(clip) or WRITTEN.has(clip) else RATE
	var steps: int = maxi(roundi(length * rate), 6)
	var tracks: Dictionary[String, int] = {}
	for title: String in _bones:
		if not STILL.has(title):
			tracks[title] = animation.add_track(Animation.TYPE_ROTATION_3D)
			animation.track_set_path(tracks[title], "Skeleton:" + title)
	var body: int = animation.add_track(Animation.TYPE_POSITION_3D)
	animation.track_set_path(body, "Skeleton:" + _base())
	var eyes: int = animation.add_track(Animation.TYPE_SCALE_3D)
	animation.track_set_path(eyes, "Skeleton:eyes")
	var lids: int = animation.add_track(Animation.TYPE_SCALE_3D)
	animation.track_set_path(lids, "Skeleton:lids")
	for key: Vector2 in _eyes(clip, length):
		animation.scale_track_insert_key(eyes, key.x, SHUT.lerp(Vector3.ONE, key.y))
		animation.scale_track_insert_key(lids, key.x, Vector3.ONE.lerp(NO_LIDS, key.y))
	for step: int in steps + 1:
		var t: float = length * step / steps
		_pose.clear()
		_lift = Vector3.ZERO
		_pose_at(clip, t, length)
		for title: String in tracks:
			var turn: Vector3 = _pose.get(title, Vector3.ZERO)
			animation.rotation_track_insert_key(tracks[title], t, Quaternion.from_euler(Vector3(-turn.x, turn.y, turn.z) * (PI / 180.0)))
		animation.position_track_insert_key(body, t, base + _lift)
	animation.optimize(0.002, 0.01, 4)
	return animation


## Các mốc (giây, độ mở mắt): rồng chớp mắt lúc đứng yên, nhắm khi ngủ, gục, ngáp hoặc cụng mũi.
static func _eyes(clip: String, length: float) -> PackedVector2Array:
	match clip:
		"idle": return _blink(2.5, 2.72, length)
		"idle_restless": return _blink(1.4, 1.6, length)
		"idle_lazy": return _blink(1.6, 2.9, length)
		"nose_touch": return _blink(length * 0.35, length * 0.75, length)
		"parent_greet", "yawn": return _blink(length * 0.3, length * 0.75, length)
		"sleep", "sleep_left", "sleep_right": return [Vector2(0, 0)]
		"defeat": return [Vector2(0, 1), Vector2(0.6, 1), Vector2(0.8, 0)]
		_: return [Vector2(0, 1)]


## Mắt khép từ [param from] và mở lại xong ở [param to].
static func _blink(from: float, to: float, length: float) -> PackedVector2Array:
	return [Vector2(0, 1), Vector2(from, 1), Vector2(from + 0.07, 0), Vector2(to - 0.07, 0), Vector2(to, 1), Vector2(length, 1)]


func _length(clip: String) -> float:
	if WRITTEN.has(clip):
		return roundf(_written[clip]["frames"] * _family["tempo"]) / FPS
	var base: String = MIXED[clip][0] if MIXED.has(clip) else clip
	return WALK_CYCLE[_rig] if base == "walk" else LENGTHS[base]


func _pose_at(clip: String, t: float, length: float) -> void:
	if WRITTEN.has(clip):
		_read(clip, t / length)
	elif MIXED.has(clip):
		_take(MIXED[clip][0], t, t / length)
		_read(MIXED[clip][1], t / length)
		if clip == "sleep_right":
			for title: String in _pose:
				_pose[title] *= Vector3(1, -1, -1)
	else:
		_take(clip, t, t / length)


## Cộng tư thế của một clip viết sẵn ở [param part] (0 tới 1), theo hệ số và bảng tên xương của họ.
func _read(clip: String, part: float) -> void:
	var source: Dictionary = _written[clip]
	for track: Dictionary in source["tracks"]:
		var value: float = _value(track["keys"], part * source["frames"])
		var axis: int = "xyz".find(track["axis"])
		if track["channel"] == "pos":
			_lift[axis] += value * _family["pos"]
			continue
		var title: String = track["bone"]
		if _family["drop"].any(func(pattern: String) -> bool: return title.match(pattern)):
			continue
		title = _family["bone_map"].get(title, title)
		if not _bones.has(title):
			title = STAND_INS.get(title, "")
		if not _bones.has(title):
			continue
		value *= _family["rot"]
		# Trong tệp: X ngẩng, Y nghiêng, Z quay trái.
		_turn(title, value if axis == 0 else 0.0, value if axis == 2 else 0.0, value if axis == 1 else 0.0)


## Giá trị ở khung [param frame]; kiểu chuyển ghi ở mốc nào thì áp cho đoạn đi vào mốc đó (AN11 §0.1).
static func _value(keys: Array, frame: float) -> float:
	for i: int in range(1, keys.size()):
		if frame > keys[i][0]:
			continue
		var t: float = clampf(inverse_lerp(keys[i - 1][0], keys[i][0], frame), 0, 1)
		match keys[i][2]:
			"in": t = 1.0 - cos(t * PI / 2)
			"out": t = sin(t * PI / 2)
			"inout": t = smoothstep(0, 1, t)
			"const": t = floorf(t)
		return lerpf(keys[i - 1][1], keys[i][1], t)
	return keys[-1][1]


func _base() -> String:
	return "spine_04" if _rig == Specs.Rig.SERPENT else "pelvis"


func _turn(title: String, pitch: float, yaw: float = 0.0, roll: float = 0.0) -> void:
	_pose[title] = _pose.get(title, Vector3.ZERO) + Vector3(pitch, yaw, roll)


## Nội suy êm qua các mốc (giây, giá trị).
static func _key(t: float, keys: Array[Vector2]) -> float:
	for i: int in range(1, keys.size()):
		if t <= keys[i].x:
			return lerpf(keys[i - 1].y, keys[i].y, smoothstep(keys[i - 1].x, keys[i].x, t))
	return keys[-1].y


func _wave_tail(phase: float, amount: float, vertical: float = 0.0) -> void:
	if _rig == Specs.Rig.SERPENT:
		for i: int in range(6, 15):
			var swing: float = sin(TAU * (phase - (i - 5) / 12.0)) * amount
			_turn("spine_%02d" % i, 0, swing * 0.45)
		return
	for i: int in range(1, 5):
		var swing: float = sin(TAU * (phase - i * 0.11)) * amount
		_turn("tail_%02d" % i, vertical, swing)


func _flap(up: float) -> void:
	for side: float in [1.0, -1.0]:
		var tag: String = "l" if side > 0 else "r"
		_turn("wing_%s_upper" % tag, 0, 0, side * up)
		_turn("wing_%s_%s" % [tag, "fore" if _rig == Specs.Rig.WINGED else "lower"], 0, 0, side * up * 0.6)


func _neck(pitch: float, yaw: float = 0.0, roll: float = 0.0) -> void:
	if _rig == Specs.Rig.SERPENT:
		for title: String in ["spine_01", "spine_02", "spine_03"]:
			_turn(title, pitch / 2.4, yaw / 3, roll / 3)
	else:
		_turn("neck_01", pitch, yaw, roll)


func _leg(front: bool, left: bool, upper: float, lower: float, splay: float = 0.0) -> void:
	var tag: String = "l" if left else "r"
	var out: float = splay if left else -splay
	match _rig:
		Specs.Rig.SERPENT:
			return
		Specs.Rig.FEATHERED:
			if not front:
				_turn("leg_%s_thigh" % tag, upper, 0, out)
				_turn("leg_%s_shin" % tag, lower)
		_:
			var stem: String = ("fin_" if _rig == Specs.Rig.AQUATIC else "leg_") + ("f" if front else "h") + tag
			_turn(stem + "_upper", upper, 0, out)
			_turn(stem + "_lower", lower)


func _take(clip: String, t: float, part: float) -> void:
	var heavy: float = 0.6 if _rig == Specs.Rig.HEAVY else 1.0
	var feathered: bool = _rig == Specs.Rig.FEATHERED
	match clip:
		"idle":
			var breath: float = 0.5 - 0.5 * cos(TAU * part)
			_lift.y = 0.014 * breath * heavy
			_turn("chest", 2.5 * breath * heavy)
			_neck(-1.5 * breath)
			var glance: float = _key(t, [Vector2(0.5, 0), Vector2(0.62 if feathered else 1.0, 1), Vector2(1.9, 1), Vector2(2.02 if feathered else 2.4, 0)])
			_turn("head", 2.0 * breath, 14.0 * glance * heavy, 4.0 * glance)
			_wave_tail(part, 9.0 * heavy)
			_flap(4.0 * breath)
		"walk":
			var swing: float = [25.0, 22.0, 18.0, 0.0, 35.0, 20.0][_rig]
			var fold: float = [40.0, 35.0, 30.0, 0.0, 50.0, 20.0][_rig]
			for left: bool in [true, false]:
				for front: bool in [true, false]:
					var phase: float = part + (0.0 if left else 0.5) + (0.25 if front else 0.0)
					_leg(front, left, sin(TAU * phase) * swing, -maxf(cos(TAU * phase), 0) * fold)
			if _rig == Specs.Rig.SERPENT:
				_lift.x = 0.03 * sin(TAU * part)
				_neck(0, 9.0 * sin(TAU * part))
				_turn("head", 0, -9.0 * sin(TAU * part))
				_wave_tail(part, 26.0)
			else:
				_lift.y = 0.03 * absf(sin(TAU * part)) * heavy
				_turn("pelvis", 0, 0, 3.0 * sin(TAU * part))
				_turn("head", 3.0 * cos(TAU * part * 2))
				_wave_tail(part, 13.0)
				_flap(4.0 * sin(TAU * part * 2))
		"eat":
			var down: float = _key(t, [Vector2(0, 0), Vector2(0.2, 1), Vector2(0.32, 1), Vector2(0.6, 0.15), Vector2(0.8, 0)])
			var chew: float = sin(TAU * 4.0 * t) * _key(t, [Vector2(0.3, 0), Vector2(0.4, 1), Vector2(0.65, 1), Vector2(0.8, 0)])
			_neck(-34.0 * down)
			_turn("head", -26.0 * down + 5.0 * chew)
			_turn("chest", -7.0 * down)
			_flap(10.0 * down)
			_wave_tail(part * 2, 10.0)
		"happy":
			var jumps: bool = _rig == Specs.Rig.FOREST or feathered or _rig == Specs.Rig.AQUATIC
			var hop: float = _key(t, [Vector2(0, 0), Vector2(0.2, -0.05), Vector2(0.38, 0.20 if jumps else 0.05), Vector2(0.55, -0.03), Vector2(0.72, 0.12 if jumps else 0.03), Vector2(0.9, 0), Vector2(1.5, 0)])
			_lift.y = hop
			for left: bool in [true, false]:
				for front: bool in [true, false]:
					var stomp: float = 24.0 * maxf(sin(TAU * t * 2 + (0.0 if left else PI)), 0) if front and _rig == Specs.Rig.HEAVY else 0.0
					_leg(front, left, maxf(hop, 0) * (130.0 if front else -110.0) + stomp, -maxf(hop, 0) * 120.0 - stomp)
			var joy: float = _key(t, [Vector2(0, 0), Vector2(0.35, 1), Vector2(1.2, 1), Vector2(1.5, 0)])
			_neck(9.0 * joy)
			_turn("head", 6.0 * joy, 0, 11.0 * sin(TAU * t * 1.6) * joy)
			_wave_tail(t * 3.0, 24.0 * joy)
			_flap(26.0 * sin(TAU * t * 2.6) * joy)
		"attack":
			var back: float = _key(t, [Vector2(0, 0), Vector2(0.38, 1), Vector2(0.5, 0), Vector2(1, 0)])
			var strike: float = _key(t, [Vector2(0.38, 0), Vector2(0.5, 1), Vector2(0.57, 1), Vector2(0.9, 0), Vector2(1, 0)])
			var reach: float = [0.25, 0.35, 0.30, 0.12, 0.18, 0.20][_rig]
			_lift = Vector3(0, -0.05 * back, -0.09 * back + reach * strike)
			for left: bool in [true, false]:
				_leg(false, left, 10.0 * back - 28.0 * strike, -8.0 * back)
				_leg(true, left, -8.0 * back + (46.0 if _rig == Specs.Rig.WINGED else 18.0) * strike, -10.0 * strike)
			_turn("chest", 7.0 * back - 6.0 * strike)
			if _rig == Specs.Rig.HEAVY:
				_neck(-22.0 * back + 12.0 * strike)
				_turn("head", -20.0 * back + 14.0 * strike)
			else:
				_neck(18.0 * back - 22.0 * strike)
				_turn("head", 8.0 * back - 8.0 * strike)
			if _rig == Specs.Rig.AQUATIC or _rig == Specs.Rig.SERPENT:
				_wave_tail(0.25, 28.0 * back - 34.0 * strike)
				if _rig == Specs.Rig.AQUATIC:
					_turn("pelvis", 0, -26.0 * back + 24.0 * strike)
			_flap(38.0 * back - 22.0 * strike)
		"hit":
			var flinch: float = _key(t, [Vector2(0, 0), Vector2(0.07, 1), Vector2(0.3, 0)]) * (0.5 if _rig == Specs.Rig.HEAVY else 1.0)
			_lift.z = -0.06 * flinch
			_turn("chest", 7.0 * flinch)
			_neck(9.0 * flinch)
			_turn("head", 12.0 * flinch, 0, 8.0 * flinch)
			_flap(14.0 * flinch)
		"defeat":
			var sway: float = _key(t, [Vector2(0, 0), Vector2(0.15, 1), Vector2(0.3, -0.8), Vector2(0.5, 0)])
			var fall: float = _key(t, [Vector2(0.25, 0), Vector2(0.75, 1), Vector2(0.82, 0.95), Vector2(0.95, 1), Vector2(1.2, 1)])
			var rest: float = _key(t, [Vector2(0.7, 0), Vector2(1.2, 1)])
			_turn("pelvis", 0, 0, 9.0 * sway + 9.0 * fall)
			_turn("head", -8.0 * rest, 11.0 * sway, 14.0 * rest)
			_lift.y = [-0.22, -0.22, -0.18, 0.0, -0.26, -0.22][_rig] * fall
			for left: bool in [true, false]:
				_leg(true, left, 42.0 * fall, 26.0 * fall, 26.0 * fall)
				_leg(false, left, 48.0 * fall if feathered else -34.0 * fall, 30.0 * fall if feathered else -20.0 * fall, 26.0 * fall)
			_neck((-46.0 if _rig != Specs.Rig.SERPENT else -92.0) * fall)
			_flap(-24.0 * fall)
		"sleep":
			var breath: float = 0.5 - 0.5 * cos(TAU * part)
			var stir: float = _key(t, [Vector2(2.2, 0), Vector2(2.7, 1), Vector2(3.2, 0)])
			_turn("spine_07" if _rig == Specs.Rig.SERPENT else "chest", 3.0 * breath * heavy)
			_lift.y = [-0.24, -0.24, -0.20, 0.0, -0.26, -0.24][_rig] + 0.012 * breath
			for left: bool in [true, false]:
				_leg(true, left, 56.0, 8.0, 34.0 if _rig == Specs.Rig.HEAVY or _rig == Specs.Rig.AQUATIC else 20.0)
				_leg(false, left, 52.0 if feathered else -66.0, 34.0 if feathered else -24.0, 28.0)
			if _rig == Specs.Rig.SERPENT:
				_neck(-94.0, 40.0)
				_turn("head", 84.0, 3.0 * stir)
			elif feathered:
				_neck(-20.0, 30.0)
				_turn("head", -14.0, 24.0 + 3.0 * stir, 8.0)
			else:
				_neck(-46.0, 22.0)
				_turn("head", 14.0, 16.0 + 3.0 * stir, 8.0)
			if _rig != Specs.Rig.SERPENT and _rig != Specs.Rig.AQUATIC:
				for i: int in range(1, 5):
					_turn("tail_%02d" % i, 0, -18.0 - 3.0 * breath)
			_flap(-22.0 + 3.0 * breath)
		"work":
			# Hai nhịp dồn sức mỗi vòng, chạm ở 0,6 s và 1,6 s.
			var beat: float = fmod(t, 1.0)
			var back: float = _key(beat, [Vector2(0, 0), Vector2(0.45, 1), Vector2(0.6, 0), Vector2(1, 0)])
			var push: float = _key(beat, [Vector2(0.45, 0), Vector2(0.6, 1), Vector2(0.7, 0.9), Vector2(1, 0)])
			_lift = Vector3(0, -0.03 * push * (1.0 if _rig == Specs.Rig.HEAVY else 0.5), -0.05 * back + 0.08 * push)
			_turn("chest", 8.0 * back - 4.0 * push)
			_neck(6.0 * back - (24.0 if _rig == Specs.Rig.HEAVY or feathered else 14.0) * push)
			_turn("head", 10.0 * back - (22.0 if _rig == Specs.Rig.HEAVY else 8.0) * push)
			match _rig:
				Specs.Rig.FOREST, Specs.Rig.HEAVY:
					for left: bool in [true, false]:
						_leg(true, left, 30.0 * back - 10.0 * push, -34.0 * back)
				Specs.Rig.FEATHERED:
					_leg(false, t < 1.0, 40.0 * back, -30.0 * back)
			_flap((44.0 * back - 20.0 * push) if _rig == Specs.Rig.WINGED else 10.0 * back)
			_wave_tail(0.25, (25.0 * back - 25.0 * push) if _rig == Specs.Rig.AQUATIC or _rig == Specs.Rig.SERPENT else 7.0 * back)
