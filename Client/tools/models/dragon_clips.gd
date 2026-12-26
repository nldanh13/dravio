extends RefCounted
## Chuyển động của sáu bộ xương, theo nhịp và biên độ trong AN07-Dragon-Keyframes.
## Mỗi tư thế là một bảng xương -> (ngẩng, quay trái, nghiêng phải) tính bằng độ; đưa chân về trước cũng là ngẩng.
## Clip đời sống lấy thẳng từ animation_keyframes.json (AN11, AN12): sửa số thì sửa ở đó.

const Specs := preload("dragon_specs.gd")
const Import := preload("dragon_import.gd")
const FPS: float = 30.0

const LENGTHS: Dictionary[String, float] = {"idle": 6.0, "walk": 0.8, "eat": 1.8, "happy": 1.5, "attack": 1.0, "hit": 0.3, "defeat": 1.2, "sleep": 4.0, "work": 2.0, "dangle": 1.2, "swim": 0.9, "breathe": 1.2, "guard": 2.4, "fly": 1.5, "idle_sit": 7.0}
const LOOPS: PackedStringArray = ["idle", "walk", "sleep", "work", "idle_restless", "idle_lazy", "walk_young", "walk_tired", "sleep_left", "sleep_right", "dangle", "swim", "guard", "fly", "idle_sit"]
## Cánh chỉ giang khi mừng, đánh, dọa hay vươn vai; còn lại khép theo mức này. Clip viết sẵn không có ở đây thì khép hờ.
const FOLDED: Dictionary[String, float] = {
	"idle": 1.0, "idle_sit": 1.0, "idle_lazy": 1.0, "idle_restless": 0.8, "walk": 1.0, "walk_young": 0.8, "walk_tired": 1.0, "eat": 1.0, "work": 0.85,
	"sleep": 1.0, "sleep_left": 1.0, "sleep_right": 1.0, "guard": 0.15, "stretch": 0.0, "evolve_pose": 0.0, "reveal_roar": 0.0, "play_pounce": 0.0, "shake_dry": 0.2,
}
const KEYFRAMES: String = "res://../GameData/GCD-1.0/animation_keyframes.json"
const FAMILY: PackedStringArray = ["QWL", "QWG", "HQD", "SRP", "FBP", "AQD"]
## Clip viết sẵn khung hình. beg_food là clip lặp nhưng ở đây chỉ xin một lượt rồi thôi.
const WRITTEN: PackedStringArray = ["nose_touch", "greet_bow", "parent_greet", "play_pounce", "play_dodge", "shy_turn", "beg_food", "yawn", "stretch", "look_sky", "evolve_pose", "idle_restless", "idle_lazy", "alert", "hungry_sniff", "shake_dry", "reveal_roar"]
## Clip cộng được trộn sẵn vào clip nền: tên mới -> (nền, phần cộng). Nằm tựa bên phải là soi gương của bên trái.
static var MIXED: Dictionary[String, PackedStringArray] = {"walk_young": ["walk", "follow_parent"], "walk_tired": ["walk", "exhausted_walk"], "sleep_left": ["sleep", "sleep_lean"], "sleep_right": ["sleep", "sleep_lean"]}
## Xương bộ rồng này không có thì phần thân gần nhất làm thay; bàn chân thì bỏ.
const STAND_INS: Dictionary[String, String] = {"spine_02": "chest", "spine_01": "chest"}
## Đuôi trong clip viết sẵn chỉ ghi ở đốt đầu: mỗi đốt sau làm lại động tác ấy trễ chừng này giây và nhẹ dần.
const TAIL_LAG: float = 0.07
const TAIL_FADE: float = 0.8
## Hơi thở là một tham số của da (dragon_paint.gdshaderinc), không phải xương.
const BREATH: NodePath = ^"Skeleton/Body:instance_shader_parameters/breath"
## Xương chỉ để kéo giãn theo gen, không chuyển động.
const STILL: PackedStringArray = ["root", "horns", "tip", "eyes", "lids", "face"]
## Tai, mào và chót cánh nhẹ nên tới sau thân chừng này giây.
const LIMP: float = 0.075
## Bảng có sẵn há hàm theo miệng mẫu. Miệng rồng ở đây rộng nên chỉ cần bấy nhiêu phần.
const JAW_SHARE: float = 0.7
## Mắt nhắm: cặp mắt ép dẹt lùi vào trong đầu, vệt mi cong hiện ra. Mắt mở thì ngược lại.
const SHUT: Vector3 = Vector3(0.9, 0.05, 0.75)
const NO_LIDS: Vector3 = Vector3(0.05, 0.05, 0.05)
const WALK_CYCLE: PackedFloat32Array = [0.8, 1.0, 1.2, 1.25, 0.6, 1.0]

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
		# Chỉ rồng không chân mới bay lượn; dáng thật của họ này vẽ trong dragon_slither.gd.
		if clip == "fly" and rig != Specs.Rig.SERPENT:
			continue
		made.add_animation(clip, _animation(clip, base))
	return made


func _animation(clip: String, base: Vector3) -> Animation:
	var length: float = _length(clip)
	var animation: Animation = Animation.new()
	animation.length = length
	animation.loop_mode = Animation.LOOP_LINEAR if LOOPS.has(clip) else Animation.LOOP_NONE
	var steps: int = maxi(roundi(length * FPS), 6)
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
	var lungs: int = animation.add_track(Animation.TYPE_VALUE)
	animation.track_set_path(lungs, BREATH)
	for step: int in ceili(length * 10.0) + 1:
		var t: float = minf(step / 10.0, length)
		animation.track_insert_key(lungs, t, snappedf(_lungs(clip, t / length, length), 0.01))
	for step: int in steps + 1:
		var t: float = length * step / steps
		_pose_at(clip, fposmod(t - LIMP, length) if LOOPS.has(clip) else maxf(t - LIMP, 0.0), length)
		var before: Dictionary[String, Vector3] = _pose.duplicate()
		_pose_at(clip, t, length)
		_mood(clip, t, t / length)
		_dangle(before, 1.0 if LOOPS.has(clip) else 1.0 - smoothstep(0.85, 1.0, t / length))
		_spread()
		for title: String in tracks:
			var turn: Vector3 = _pose.get(title, Vector3.ZERO)
			animation.rotation_track_insert_key(tracks[title], t, Quaternion.from_euler(Vector3(-turn.x, turn.y, turn.z) * (PI / 180.0)))
		animation.position_track_insert_key(body, t, base + _lift)
	animation.optimize(0.002, 0.01, 4)
	return animation


## Các mốc (giây, độ mở mắt): rồng chớp mắt lúc đứng yên, nhắm khi ngủ, gục, ngáp hoặc cụng mũi.
static func _eyes(clip: String, length: float) -> PackedVector2Array:
	match clip:
		# Chớp mắt ngay lúc bắt đầu ngoái đầu, rồi một lần chớp đôi.
		"idle": return [Vector2(0, 1), Vector2(0.95, 1), Vector2(1.02, 0), Vector2(1.08, 0), Vector2(1.18, 1), Vector2(3.55, 1), Vector2(3.62, 0), Vector2(3.68, 0), Vector2(3.78, 1), Vector2(5.2, 1), Vector2(5.27, 0), Vector2(5.36, 1), Vector2(5.44, 1), Vector2(5.51, 0), Vector2(5.57, 0), Vector2(5.7, 1), Vector2(length, 1)]
		"eat": return _blink(1.3, 1.65, length)
		"shake_dry": return _blink(length * 0.15, length * 0.85, length)
		"hit": return [Vector2(0, 1), Vector2(0.06, 0), Vector2(0.2, 0), Vector2(0.3, 1)]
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
	_pose.clear()
	_lift = Vector3.ZERO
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
		if title.begins_with("tail_"):
			value *= _tail_part()
		elif title == "jaw":
			value *= JAW_SHARE
		_turn(title, value if axis == 0 else 0.0, value if axis == 2 else 0.0, value if axis == 1 else 0.0)
		if track["bone"] == "tail_01":
			_trail(clip, track["keys"], part, axis, title)


## Các đốt đuôi sau đốt đầu kéo theo trễ dần.
func _trail(clip: String, keys: Array, part: float, axis: int, first: String) -> void:
	var from: int = _bones.find(first)
	var frames: float = _written[clip]["frames"]
	var seconds: float = frames * _family["tempo"] / FPS
	# Phần cộng vào bước đi, dáng ngủ cũng lặp theo clip nền.
	var loops: bool = LOOPS.has(clip) or not WRITTEN.has(clip)
	var share: float = 1.0 if _rig == Specs.Rig.SERPENT else _tail_part()
	var count: int = 4 if _rig == Specs.Rig.SERPENT else _tail_count()
	for i: int in range(1, count):
		if from + i >= _bones.size() or _bones[from + i].get_slice("_", 0) != first.get_slice("_", 0):
			return
		var late: float = part - i * share * TAIL_LAG / seconds
		late = fposmod(late, 1.0) if loops else maxf(late, 0.0)
		var value: float = _value(keys, late * frames) * _family["rot"] * share * pow(TAIL_FADE, i * share)
		if not loops:
			# Hết clip thì cả đuôi phải về kịp chỗ của dáng kế tiếp.
			value = lerpf(value, _value(keys, frames) * _family["rot"] * share * pow(TAIL_FADE, i * share), smoothstep(0.85, 1.0, part))
		_turn(_bones[from + i], value if axis == 0 else 0.0, value if axis == 2 else 0.0, value if axis == 1 else 0.0)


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


## Động tác viết cho ngực và cổ được chia ra eo và hai đốt cổ, để lưng và cổ uốn cong chứ không gãy ở một chỗ.
func _spread() -> void:
	if _bones.has("waist"):
		var chest: Vector3 = _pose.get("chest", Vector3.ZERO)
		_pose["chest"] = chest * 0.55
		_turn("waist", chest.x * 0.45, chest.y * 0.45, chest.z * 0.45)
	if _bones.has("neck_02"):
		var neck: Vector3 = _pose.get("neck_01", Vector3.ZERO)
		_pose["neck_01"] = neck * 0.5
		_turn("neck_02", neck.x * 0.5, neck.y * 0.5, neck.z * 0.5)


## Số đốt đuôi, và phần của mỗi đốt so với đuôi bốn đốt mà các biên độ ở dưới được viết cho.
func _tail_count() -> int:
	return 4 if _rig == Specs.Rig.FEATHERED else 6


func _tail_part() -> float:
	return 0.62 if _rig == Specs.Rig.FEATHERED else 4.0 / 6.0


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


## Một nhịp thở: hít nhanh, thở ra chậm, nghỉ một chút.
static func _breath(part: float) -> float:
	var at: float = fposmod(part, 1.0)
	return smoothstep(0.0, 0.4, at) - smoothstep(0.42, 0.95, at)


## Hơi trong lồng ngực ở [param part] của clip: 0 là dáng nghỉ, 1 là hít căng, âm là hóp lại. Shader làm da ngực và bụng phồng theo.
static func _lungs(clip: String, part: float, length: float) -> float:
	match clip:
		"sleep", "sleep_left", "sleep_right": return 1.2 * (0.5 - 0.5 * cos(TAU * part))
		"walk", "walk_young", "walk_tired", "swim": return 0.45 * _breath(part)
		"guard": return 0.35 + 0.5 * _breath(part * 2.0)
		# Hít đầy ngực rồi dồn hết hơi ra theo đòn.
		"breathe": return _key(part, [Vector2(0, 0), Vector2(0.24, 1.45), Vector2(0.32, 1.5), Vector2(0.8, -0.45), Vector2(1, 0)])
		"attack": return _key(part, [Vector2(0, 0), Vector2(0.36, 0.9), Vector2(0.52, -0.3), Vector2(1, 0)])
		"yawn": return _key(part, [Vector2(0, 0), Vector2(0.5, 1.4), Vector2(0.62, 1.4), Vector2(0.9, -0.2), Vector2(1, 0)])
		"hit": return -0.4 * sin(PI * part)
		"defeat": return _key(part, [Vector2(0, 0), Vector2(0.4, 0.6), Vector2(1, -0.3)])
		_: return _breath(part * maxf(roundf(length / 3.0), 1.0))


## Đuôi vung theo [param swing] (giây -> (ngẩng, quay trái)), đốt sau trễ hơn đốt trước [param lag] giây và vung rộng hơn.
func _whip(t: float, lag: float, swing: Callable) -> void:
	if _rig == Specs.Rig.SERPENT:
		for i: int in range(6, 15):
			var at: Vector2 = swing.call(t - (i - 5) * lag * 0.5)
			_turn("spine_%02d" % i, at.x * 0.25, at.y * 0.45)
		return
	var part: float = _tail_part()
	for i: int in range(1, _tail_count() + 1):
		var at: Vector2 = swing.call(t - i * lag * part) * part
		_turn("tail_%02d" % i, at.x * (0.7 + 0.16 * i * part), at.y * (0.55 + 0.26 * i * part))


func _wave_tail(phase: float, amount: float, vertical: float = 0.0) -> void:
	if _rig == Specs.Rig.SERPENT:
		for i: int in range(6, 15):
			var swing: float = sin(TAU * (phase - (i - 5) / 12.0)) * amount
			_turn("spine_%02d" % i, 0, swing * 0.45)
		return
	var part: float = _tail_part()
	for i: int in range(1, _tail_count() + 1):
		var swing: float = sin(TAU * (phase - i * 0.11 * part)) * amount * part
		_turn("tail_%02d" % i, vertical * part, swing)


func _flap(up: float) -> void:
	for side: float in [1.0, -1.0]:
		var tag: String = "l" if side > 0 else "r"
		_turn("wing_%s_tip" % tag, 0, 0, side * up * 0.5)
		_turn("wing_%s_upper" % tag, 0, 0, side * up)
		_turn("wing_%s_%s" % [tag, "fore" if _rig == Specs.Rig.WINGED else "lower"], 0, 0, side * up * 0.6)


## Mở miệng [param open] độ.
func _gape(open: float) -> void:
	_turn("jaw", -open)


## Tai vểnh tới trước (dương) hay cụp ra sau (âm), và một bên giật riêng. Mào chim dựng theo; vây má thì xòe, khép.
func _ears(perk: float, left: float = 0.0, right: float = 0.0) -> void:
	var share: float = 0.75 if _rig == Specs.Rig.AQUATIC else 1.0
	for side: float in [1.0, -1.0]:
		var at: float = (perk + (left if side > 0.0 else right)) * share
		_turn("ear_left" if side > 0.0 else "ear_right", -at, side * at * 0.7, side * at * 0.6)
	_turn("crest", -perk * 0.8)


## Miệng và tai của từng clip. Clip viết sẵn có hàm riêng trong bảng thì ở đây chỉ thêm tai.
func _mood(clip: String, t: float, part: float) -> void:
	var breath: float = _breath(part * 2.0)
	match clip:
		"idle":
			# Hé miệng theo hơi thở, kêu khẽ lúc ngoái đầu; hai tai giật lệch nhau, vểnh về phía đang nhìn.
			var call: float = _key(t, [Vector2(1.5, 0), Vector2(1.62, 1), Vector2(1.78, 0.35), Vector2(1.9, 0.9), Vector2(2.15, 0)])
			var look: float = _key(t, [Vector2(0.95, 0), Vector2(1.2, 1), Vector2(2.3, 0.8), Vector2(2.7, 0), Vector2(3.55, 0), Vector2(3.8, 0.8), Vector2(4.5, 0.7), Vector2(4.9, 0)])
			_gape(1.5 + 3.5 * breath + 13.0 * call)
			_ears(-5.0 * breath + 17.0 * look, _twitch(t, 0.5) + _twitch(t, 5.0) + _twitch(t, 5.2), _twitch(t, 3.0) + _twitch(t, 3.2))
		"idle_sit":
			# Ngồi thở há miệng một lúc rồi ngậm lại nghe ngóng.
			var pant: float = _key(t, [Vector2(0.4, 0), Vector2(0.8, 1), Vector2(3.0, 1), Vector2(3.4, 0), Vector2(6.8, 0)])
			var listen: float = _key(t, [Vector2(4.8, 0), Vector2(5.1, 1), Vector2(6.3, 0.9), Vector2(6.8, 0)])
			_gape(1.5 + 2.0 * breath + pant * (11.0 + 5.0 * sin(TAU * 3.0 * t)))
			_ears(-7.0 * pant + 24.0 * listen, _twitch(t, 2.0) + _twitch(t, 5.7), _twitch(t, 3.6) + _twitch(t, 3.8))
		"walk", "walk_young", "walk_tired":
			var bounce: float = sin(TAU * part * 2.0)
			if clip == "walk_tired":
				_gape(9.0 + 5.0 * bounce)
				_ears(-24.0 + 4.0 * bounce)
			else:
				_gape((6.0 if clip == "walk_young" else 3.0) + 2.5 * bounce)
				_ears((8.0 if clip == "walk_young" else 0.0) + 8.0 * bounce)
		"eat":
			# Há to trước khi cắn, nhai bốn nhịp mỗi giây, ngẩng lên thì nuốt.
			var bite: float = _key(t, [Vector2(0.06, 0), Vector2(0.24, 1), Vector2(0.36, 0.2), Vector2(1.2, 0), Vector2(1.36, 0.45), Vector2(1.5, 0)])
			var chew: float = _key(t, [Vector2(0.34, 0), Vector2(0.44, 1), Vector2(1.55, 0.8), Vector2(1.7, 0)])
			_gape(24.0 * bite + chew * (8.0 - 8.0 * cos(TAU * 4.0 * t)))
			_ears(-10.0 * chew, 7.0 * chew * sin(TAU * 4.0 * t), 7.0 * chew * sin(TAU * 4.0 * t + 1.2))
		"happy":
			var joy: float = _key(t, [Vector2(0, 0), Vector2(0.3, 1), Vector2(1.2, 1), Vector2(1.5, 0)])
			_gape(joy * (17.0 + 6.0 * sin(TAU * t * 2.2)))
			_ears(20.0 * joy, 9.0 * joy * sin(TAU * t * 3.2), 9.0 * joy * sin(TAU * t * 3.2 + PI))
		"attack":
			# Cụp tai, nhe răng lúc lấy đà, há hết cỡ ngay trước cú đớp rồi sập hàm.
			_gape(_key(t, [Vector2(0, 0), Vector2(0.2, 9), Vector2(0.37, 14), Vector2(0.45, 31), Vector2(0.5, 28), Vector2(0.56, 3), Vector2(0.7, 8), Vector2(1.0, 0)]))
			_ears(_key(t, [Vector2(0, 0), Vector2(0.22, -28), Vector2(0.7, -26), Vector2(1.0, 0)]))
		"hit":
			_gape(_key(t, [Vector2(0, 0), Vector2(0.07, 19), Vector2(0.3, 0)]))
			_ears(_key(t, [Vector2(0, 0), Vector2(0.06, -30), Vector2(0.2, -16), Vector2(0.3, 0)]))
		"defeat":
			_gape(_key(t, [Vector2(0, 0), Vector2(0.15, 18), Vector2(0.4, 8), Vector2(0.86, 13), Vector2(1.2, 7)]))
			_ears(_key(t, [Vector2(0, 0), Vector2(0.2, -20), Vector2(0.9, -36), Vector2(1.2, -30)]))
		"sleep", "sleep_left", "sleep_right":
			var slow: float = 0.5 - 0.5 * cos(TAU * part)
			_gape(1.0 + 4.0 * slow)
			_ears(-22.0 - 3.0 * slow, _twitch(t, 2.4) + _twitch(t, 2.6), _twitch(t, 1.0))
		"breathe":
			_gape(_key(t, [Vector2(0, 0), Vector2(0.3, 5), Vector2(0.38, 2), Vector2(0.5, 31), Vector2(0.95, 28), Vector2(1.08, 6), Vector2(1.2, 0)]) + 1.5 * sin(TAU * 11.0 * t) * _key(t, [Vector2(0.48, 0), Vector2(0.56, 1), Vector2(0.9, 1), Vector2(0.98, 0)]))
			_ears(_key(t, [Vector2(0, 0), Vector2(0.3, 12), Vector2(0.5, -30), Vector2(0.95, -28), Vector2(1.2, 0)]))
		"guard":
			_gape(8.0 + 4.0 * breath)
			_ears(-22.0 + 4.0 * breath)
		"dangle":
			_gape(12.0 + 7.0 * sin(TAU * part * 2.0))
			_ears(-6.0 + 14.0 * sin(TAU * part - 0.7))
		"swim":
			_gape(4.0 + 3.0 * sin(TAU * part * 2.0))
			_ears(-12.0 + 5.0 * sin(TAU * part * 2.0))
		"work":
			_gape(3.0 + 6.0 * maxf(sin(TAU * part * 2.0 - 0.9), 0.0))
			_ears(-8.0 + 9.0 * sin(TAU * part * 2.0))
		"fly":
			_gape(3.0 + 2.0 * sin(TAU * part))
			_ears(-18.0 + 5.0 * sin(TAU * part * 2.0))
		"yawn":
			_ears(-26.0 * _key(part, [Vector2(0.15, 0), Vector2(0.4, 1), Vector2(0.65, 1), Vector2(0.85, 0)]))
		"reveal_roar":
			_ears(_key(part, [Vector2(0, 0), Vector2(0.3, 16), Vector2(0.48, -32), Vector2(0.7, -28), Vector2(1, 0)]))
		"alert", "look_sky", "hungry_sniff":
			_ears(26.0 * _key(part, [Vector2(0, 0), Vector2(0.18, 1), Vector2(0.8, 0.9), Vector2(1, 0)]))
			if clip != "alert":
				_gape(5.0 * _key(part, [Vector2(0.2, 0), Vector2(0.4, 1), Vector2(0.6, 0.4), Vector2(0.9, 0)]))
		"shy_turn", "play_dodge":
			_ears(-26.0 * _key(part, [Vector2(0, 0), Vector2(0.25, 1), Vector2(0.75, 1), Vector2(1, 0)]))
		"shake_dry":
			# Rũ nước: tai và môi đập sang hai bên theo đầu.
			var shake: float = _key(part, [Vector2(0.08, 0), Vector2(0.25, 1), Vector2(0.75, 1), Vector2(0.92, 0)])
			_gape(7.0 * shake * (1.0 + sin(TAU * t * 7.0)))
			_ears(0.0, 26.0 * shake * sin(TAU * t * 7.0), -26.0 * shake * sin(TAU * t * 7.0))
		"play_pounce", "beg_food", "greet_bow", "parent_greet", "evolve_pose":
			var bright: float = _key(part, [Vector2(0, 0), Vector2(0.25, 1), Vector2(0.75, 1), Vector2(1, 0)])
			_ears(18.0 * bright, 8.0 * bright * sin(TAU * t * 2.0), 8.0 * bright * sin(TAU * t * 2.0 + 2.0))
			if clip != "beg_food":
				_gape(10.0 * bright)
		_:
			# Còn lại là các dáng thư thả: nose_touch, stretch, idle_restless, idle_lazy.
			_gape(6.0 * sin(PI * part) * (0.5 + 0.5 * sin(TAU * part * 2.0)))
			_ears(-12.0 * sin(PI * part), _twitch(part, 0.3), _twitch(part, 0.6))


## Một cái giật tai ở giây [param at].
static func _twitch(t: float, at: float) -> float:
	return -30.0 * _key(t, [Vector2(at, 0), Vector2(at + 0.05, 1), Vector2(at + 0.17, 0)])


## Tai, mào và chót cánh còn ở lại chỗ cũ khi thân đã đi, rồi mới theo tới.
func _dangle(before: Dictionary[String, Vector3], share: float) -> void:
	var head: Vector3 = Vector3.ZERO
	for title: String in ["spine_01", "spine_02", "chest", "neck_01", "head"]:
		head += (before.get(title, Vector3.ZERO) as Vector3) - (_pose.get(title, Vector3.ZERO) as Vector3)
	head = (head * 1.1 * share).clampf(-26.0, 26.0)
	for title: String in ["ear_left", "ear_right", "crest"]:
		_turn(title, head.x, head.y, head.z)
	for tag: String in ["l", "r"]:
		var late: float = 0.0
		for title: String in ["wing_%s_upper" % tag, "wing_%s_fore" % tag, "wing_%s_lower" % tag]:
			late += (before.get(title, Vector3.ZERO) as Vector3).z - (_pose.get(title, Vector3.ZERO) as Vector3).z
		_turn("wing_%s_tip" % tag, 0, 0, clampf(late * 1.3 * share, -32.0, 32.0))


## Cánh khép bao nhiêu ở giây [param t]: 0 là giang như lúc dựng hình, 1 là gọn hẳn. dragon_feet.gd tính góc cho từng loài.
static func folded(clip: String, t: float) -> float:
	var share: float = FOLDED.get(clip, 0.5 if WRITTEN.has(clip) else 0.0)
	if clip in ["idle", "idle_sit"]:
		# Đứng, ngồi lâu thì hé cánh rũ một cái rồi khép lại.
		share -= 0.3 * _key(t, [Vector2(2.7, 0), Vector2(2.95, 1), Vector2(3.1, 0.6), Vector2(3.25, 0.9), Vector2(3.8, 0)])
	return share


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
				# Gối chim gập ra trước, cổ chân gập ra sau.
				_turn("leg_%s_shin" % tag, -lower * 0.9)
				_turn("leg_%s_foot" % tag, lower * 1.3)
		_:
			var stem: String = ("fin_" if _rig == Specs.Rig.AQUATIC else "leg_") + ("f" if front else "h") + tag
			_turn(stem + "_upper", upper, 0, out)
			_turn(stem + "_lower", lower)
			# Bàn chân buông trễ nửa góc của khớp trên.
			_turn(stem + "_foot", -lower * 0.55 if front else lower * 0.35)


func _take(clip: String, t: float, part: float) -> void:
	var heavy: float = 0.6 if _rig == Specs.Rig.HEAVY else 1.0
	var feathered: bool = _rig == Specs.Rig.FEATHERED
	var serpent: bool = _rig == Specs.Rig.SERPENT
	match clip:
		"idle":
			# Hai nhịp thở mỗi vòng; thân dồn trọng tâm sang trái rồi sang phải, bàn chân đứng yên (dragon_feet.gd).
			var breath: float = _breath(part * 2.0)
			var late: float = _breath(part * 2.0 - 0.08)
			var sway: float = sin(TAU * part)
			_lift = Vector3(0.045 * sway, 0.022 * breath * heavy - 0.014 * absf(sway), 0.0)
			_turn(_base(), 0, 3.4 * sway, 3.0 * sway)
			_neck(-3.4 * late, 0, -1.6 * sway)
			# Ngoái trái lâu, liếc phải nhanh; chim thì giật cục. Đầu nghiêng như đang tò mò.
			var quick: float = 0.12 if feathered else 0.38
			var left: float = _key(t, [Vector2(1.0, 0), Vector2(1.0 + quick, 1.06), Vector2(1.18 + quick, 1), Vector2(2.4, 0.94), Vector2(2.4 + quick * 1.3, 0)])
			var right: float = _key(t, [Vector2(3.6, 0), Vector2(3.6 + quick * 0.8, 1.05), Vector2(3.8 + quick, 1), Vector2(4.6, 1), Vector2(4.6 + quick * 1.4, 0)])
			if serpent:
				_turn("spine_02", 2.0 * breath, 0, -1.6 * sway)
			else:
				_turn("chest", 4.6 * breath * heavy, -3.4 * sway + (7.0 * left - 5.0 * right) * heavy, -4.6 * sway)
			_neck(-6.0 * right, (13.0 * left - 9.0 * right) * heavy)
			_turn("head", 3.0 * late + 5.0 * left, (19.0 * left - 15.0 * right) * heavy, 6.0 * left - 10.0 * right + 0.6 * sway)
			var flick: float = 5.0 if _rig == Specs.Rig.AQUATIC else 13.0 * heavy
			# Hải long đuôi dài, quét rộng quá là chạm thẻ máu trong trận.
			var wide: float = 0.72 if _rig == Specs.Rig.AQUATIC else heavy
			_whip(t, 0.16, func(at: float) -> Vector2:
				var beat: float = fposmod(at, 6.0)
				var snap: float = _key(beat, [Vector2(4.7, 0), Vector2(4.85, -0.35), Vector2(5.02, 1), Vector2(5.25, -0.4), Vector2(5.55, 0)])
				return Vector2(5.5 * sin(TAU * at / 3.0) + 3.0 * snap, 16.0 * wide * sin(TAU * at / 6.0) + 6.0 * wide * sin(TAU * at / 2.0) + flick * snap))
			# Cánh phập phồng theo hơi thở, thỉnh thoảng rũ lại cho gọn.
			var settle: float = _key(t, [Vector2(2.75, 0), Vector2(2.9, 1), Vector2(3.05, 0.2), Vector2(3.18, 0.8), Vector2(3.5, 0)])
			_flap(4.0 * late + (5.0 if feathered else 9.0) * settle)
		"walk":
			# Mỗi chân sau chạm đất ở 0,25 và 0,75, chân trước ở 0 và 0,5. Bàn chân thật do dragon_feet.gd đặt.
			var swing: float = [25.0, 22.0, 18.0, 0.0, 35.0, 20.0][_rig]
			var fold: float = [40.0, 35.0, 30.0, 0.0, 50.0, 20.0][_rig]
			for left: bool in [true, false]:
				for front: bool in [true, false]:
					var phase: float = part + (0.0 if left else 0.5) + (0.25 if front else 0.0)
					_leg(front, left, sin(TAU * phase) * swing, -maxf(cos(TAU * phase), 0) * fold)
			if serpent:
				_lift = Vector3(0.035 * sin(TAU * part), 0.008 * sin(TAU * part * 2), 0)
				_turn("spine_04", 0, 5.0 * sin(TAU * (part + 0.1)))
				_neck(1.5 * sin(TAU * part * 2), 11.0 * sin(TAU * (part + 0.05)))
				# Đầu luôn nhìn thẳng dù thân uốn.
				_turn("head", -1.5 * sin(TAU * part * 2), -15.0 * sin(TAU * (part + 0.06)), 4.0 * sin(TAU * part))
				_wave_tail(part, 27.0)
			else:
				var cycle: float = _length("walk")
				var waddle: float = [3.8, 3.6, 5.2, 0.0, 6.5, 7.0][_rig]
				# Dồn sang chân sau đang trụ, hông bên ấy cao hơn và đưa theo chân bước tới.
				var side: float = cos(TAU * (part - 0.45))
				var hip: float = -7.0 * cos(TAU * (part - 0.25))
				var shoulder: float = -6.0 * cos(TAU * part)
				var bob: float = -cos(TAU * 2.0 * (part - 0.3))
				_lift = Vector3(0.022 * side * (1.5 if _rig == Specs.Rig.AQUATIC else 1.0), (0.02 if _rig == Specs.Rig.HEAVY else 0.034) * bob + 0.006, 0)
				_turn("pelvis", 1.2 * bob, hip, waddle * side)
				_turn("chest", -1.8 * sin(TAU * 2.0 * (part - 0.3)), shoulder - hip, -waddle * 1.3 * side)
				var nod: float = -cos(TAU * 2.0 * (part - 0.38))
				# Chim thò đầu rồi khựng lại theo từng bước.
				var peck: float = _key(fposmod(part * 2.0, 1.0), [Vector2(0, -1), Vector2(0.35, 1), Vector2(1, -1)]) if feathered else 0.0
				_neck(-3.0 * nod - 11.0 * peck, -shoulder * 0.5, waddle * 0.2 * side)
				_turn("head", 4.0 * nod + 11.0 * peck, -shoulder * 0.5, waddle * 0.1 * side)
				_whip(t, 0.06, func(at: float) -> Vector2:
					return Vector2(-3.5 * cos(TAU * 2.0 * (at / cycle - 0.4)), 15.0 * heavy * cos(TAU * (at / cycle - 0.2))))
				_flap(5.0 * -cos(TAU * 2.0 * (part - 0.42)) + 2.0)
		"eat":
			# Ngửi, cắm xuống, ba miếng gặm, rồi ngẩng lên nuốt và rung đuôi khoái chí.
			var down: float = _key(t, [Vector2(0, 0), Vector2(0.1, -0.12), Vector2(0.32, 1), Vector2(1.12, 0.94), Vector2(1.36, -0.2), Vector2(1.56, -0.12), Vector2(1.8, 0)])
			var late: float = _key(t - 0.04, [Vector2(0, 0), Vector2(0.1, -0.12), Vector2(0.32, 1), Vector2(1.12, 0.94), Vector2(1.36, -0.2), Vector2(1.56, -0.12), Vector2(1.76, 0)])
			var chew: float = sin(TAU * 4.0 * t) * _key(t, [Vector2(0.3, 0), Vector2(0.42, 1), Vector2(1.0, 1), Vector2(1.15, 0)])
			var tug: float = _key(fposmod(t, 0.27) / 0.27, [Vector2(0, 0), Vector2(0.3, 1), Vector2(1, 0)]) * _key(t, [Vector2(0.36, 0), Vector2(0.45, 1), Vector2(1.0, 1), Vector2(1.1, 0)])
			_lift = Vector3(0, -0.02 * maxf(down, 0), 0.02 * down - 0.012 * tug)
			_turn("spine_02" if serpent else "chest", (-20.0 if feathered else -8.0) * down)
			_neck(-34.0 * down + 5.0 * tug)
			_turn("head", -24.0 * late + 6.0 * chew, 5.0 * chew * sin(t * 5.0), 7.0 * tug * sin(t * 9.0))
			_flap(9.0 * maxf(down, 0) + 3.0 * chew)
			var joy: float = _key(t, [Vector2(0.2, 0), Vector2(0.6, 0.6), Vector2(1.2, 1), Vector2(1.55, 1), Vector2(1.8, 0)])
			_whip(t, 0.05, func(at: float) -> Vector2: return Vector2(4.0 * joy, 13.0 * joy * heavy * sin(TAU * at * 2.4)))
		"happy":
			var jumps: bool = _rig == Specs.Rig.FOREST or feathered or _rig == Specs.Rig.AQUATIC
			var hop: float = _key(t, [Vector2(0, 0), Vector2(0.2, -0.065), Vector2(0.38, 0.20 if jumps else 0.05), Vector2(0.55, -0.045), Vector2(0.72, 0.12 if jumps else 0.03), Vector2(0.9, -0.025), Vector2(1.08, 0.006), Vector2(1.25, 0), Vector2(1.5, 0)])
			_lift.y = hop
			for left: bool in [true, false]:
				for front: bool in [true, false]:
					var stomp: float = 24.0 * maxf(sin(TAU * t * 2 + (0.0 if left else PI)), 0) if front and _rig == Specs.Rig.HEAVY else 0.0
					_leg(front, left, maxf(hop, 0) * (130.0 if front else -110.0) + stomp, -maxf(hop, 0) * 120.0 - stomp)
			var joy: float = _key(t, [Vector2(0, 0), Vector2(0.35, 1), Vector2(1.2, 1), Vector2(1.5, 0)])
			# Bật lên thì ngực rướn trước, rơi xuống thì chúi; đầu và đuôi tới sau thân một nhịp.
			var tilt: float = _key(t, [Vector2(0, 0), Vector2(0.16, -0.7), Vector2(0.32, 1), Vector2(0.52, -0.8), Vector2(0.68, 0.7), Vector2(0.88, -0.5), Vector2(1.1, 0.2), Vector2(1.35, 0), Vector2(1.5, 0)])
			var after: float = _key(t - 0.07, [Vector2(0, 0), Vector2(0.16, -0.7), Vector2(0.32, 1), Vector2(0.52, -0.8), Vector2(0.68, 0.7), Vector2(0.88, -0.5), Vector2(1.1, 0.2), Vector2(1.35, 0), Vector2(1.43, 0)])
			_turn("spine_02" if serpent else "chest", 6.0 * tilt * heavy, 0, 4.0 * sin(TAU * t * 1.6) * joy)
			_neck(8.0 * joy + 5.0 * after, 0, 3.0 * sin(TAU * t * 1.6 - 0.5) * joy)
			_turn("head", 6.0 * joy + 5.0 * after, 0, 11.0 * sin(TAU * t * 1.6 - 0.9) * joy)
			_whip(t, 0.045, func(at: float) -> Vector2: return Vector2(6.0 * after, 21.0 * joy * sin(TAU * at * 2.2)))
			_flap(25.0 * sin(TAU * t * 2.6) * joy)
		"attack":
			# Lấy đà có khựng, rồi hông, ngực, cổ, đầu lần lượt quất tới; chạm ở 0,5 s, đi quá đà rồi mới về.
			var wind: Array[Vector2] = [Vector2(0, 0), Vector2(0.24, 0.92), Vector2(0.38, 1), Vector2(0.49, 0), Vector2(1, 0)]
			var lash: Array[Vector2] = [Vector2(0.37, 0), Vector2(0.49, 1), Vector2(0.57, 0.96), Vector2(0.74, 0.18), Vector2(0.84, -0.1), Vector2(1, 0)]
			var back: float = _key(t, wind)
			var strike: float = _key(t, lash)
			var late_back: float = _key(minf(t, t - 0.03 + 0.03 * smoothstep(0.85, 1.0, t)), wind)
			var late_strike: float = _key(minf(t, t - 0.025 + 0.025 * smoothstep(0.85, 1.0, t)), lash)
			var reach: float = [0.25, 0.35, 0.30, 0.12, 0.18, 0.20][_rig]
			_lift = Vector3(0, -0.06 * back + 0.02 * strike, -0.10 * back + reach * strike)
			for left: bool in [true, false]:
				_leg(false, left, 10.0 * back - 28.0 * strike, -8.0 * back)
				_leg(true, left, -8.0 * back + (46.0 if _rig == Specs.Rig.WINGED else 18.0) * strike, -10.0 * strike)
			_turn(_base(), -3.0 * back + 3.0 * strike, 5.0 * back - 4.0 * strike)
			_turn("spine_02" if serpent else "chest", 9.0 * back - 8.0 * strike, 4.0 * back - 4.0 * strike, 3.0 * back)
			if _rig == Specs.Rig.HEAVY:
				_neck(-22.0 * late_back + 14.0 * late_strike)
				_turn("head", -20.0 * late_back + 17.0 * late_strike)
			else:
				_neck(22.0 * late_back - 24.0 * late_strike, -5.0 * late_back)
				_turn("head", 9.0 * late_back - 6.0 * late_strike, -4.0 * late_back, -6.0 * late_back)
			var turned: float = 1.0 if _rig == Specs.Rig.AQUATIC else 0.0
			var power: float = 30.0 if _rig == Specs.Rig.AQUATIC or serpent else 15.0 * heavy
			_whip(t, 0.035, func(at: float) -> Vector2:
				var end: float = 1.0 - smoothstep(0.9, 1.0, t)
				return Vector2(9.0 * _key(at, wind) - 7.0 * _key(at, lash), power * (_key(at, wind) - 1.15 * _key(at, lash))) * end)
			_turn("chest" if not serpent else "spine_03", 0, turned * (-14.0 * back + 12.0 * strike))
			_flap(40.0 * back - 24.0 * strike)
		"hit":
			# Đầu bật đi trước, thân theo sau, rồi hơi quá đà về phía trước.
			var jolt: Array[Vector2] = [Vector2(0, 0), Vector2(0.06, 1), Vector2(0.2, -0.18), Vector2(0.3, 0)]
			var flinch: float = _key(t, jolt) * (0.5 if _rig == Specs.Rig.HEAVY else 1.0)
			var slow: float = _key(t, [Vector2(0, 0), Vector2(0.09, 1), Vector2(0.24, -0.1), Vector2(0.3, 0)]) * (0.5 if _rig == Specs.Rig.HEAVY else 1.0)
			_lift = Vector3(0, -0.025 * absf(slow), -0.07 * slow)
			_turn("spine_02" if serpent else "chest", 8.0 * slow, -4.0 * slow, 5.0 * slow)
			_neck(10.0 * flinch, 7.0 * flinch)
			_turn("head", 13.0 * flinch, 9.0 * flinch, 11.0 * flinch)
			_flap(17.0 * slow)
			_whip(t, 0.02, func(at: float) -> Vector2: return Vector2(8.0, 12.0) * _key(at, jolt) * (1.0 - smoothstep(0.24, 0.3, t)))
		"defeat":
			# Loạng choạng, khuỵu chân trước rồi chân sau, đổ nghiêng, đầu và đuôi rơi sau cùng và nảy nhẹ.
			var sway: float = _key(t, [Vector2(0, 0), Vector2(0.13, 1), Vector2(0.3, -0.9), Vector2(0.48, 0)])
			var kneel: float = _key(t, [Vector2(0.18, 0), Vector2(0.5, 0.75), Vector2(0.7, 1), Vector2(1.2, 1)])
			var fall: float = _key(t, [Vector2(0.28, 0), Vector2(0.74, 1), Vector2(0.82, 0.93), Vector2(0.92, 1), Vector2(1.2, 1)])
			var roll: float = _key(t, [Vector2(0.36, 0), Vector2(0.76, 1.08), Vector2(0.95, 1), Vector2(1.2, 1)])
			var limp: float = _key(t, [Vector2(0.3, 0), Vector2(0.56, 0.45), Vector2(0.86, 1.04), Vector2(0.97, 0.94), Vector2(1.08, 1), Vector2(1.2, 1)])
			var rest: float = _key(t, [Vector2(0.7, 0), Vector2(1.2, 1)])
			_turn("pelvis", 0, 6.0 * sway, 9.0 * sway + 9.0 * roll)
			_turn("chest", -9.0 * (kneel - fall), -5.0 * sway)
			_turn("head", -8.0 * rest + 14.0 * (kneel - limp), 11.0 * sway, 14.0 * rest)
			_lift = Vector3(0.03 * sway, [-0.22, -0.22, -0.18, 0.0, -0.26, -0.22][_rig] * fall, 0)
			for left: bool in [true, false]:
				_leg(true, left, 42.0 * kneel, 26.0 * kneel, 26.0 * kneel)
				_leg(false, left, 48.0 * fall if feathered else -34.0 * fall, 30.0 * fall if feathered else -20.0 * fall, 26.0 * fall)
			_neck((-46.0 if not serpent else -92.0) * limp, 7.0 * sway)
			_flap(-24.0 * limp + 20.0 * absf(sway))
			_whip(t, 0.05, func(at: float) -> Vector2:
				return Vector2((0.0 if serpent else 16.0) * _key(at, [Vector2(0.4, 0), Vector2(0.68, 1), Vector2(0.86, 0), Vector2(0.94, 0.25), Vector2(1.0, 0)]), 14.0 * _key(at, [Vector2(0, 0), Vector2(0.14, 1), Vector2(0.34, -0.8), Vector2(0.6, 0)])))
		"sleep":
			var breath: float = 0.5 - 0.5 * cos(TAU * part)
			var stir: float = _key(t, [Vector2(2.2, 0), Vector2(2.7, 1), Vector2(3.2, 0)])
			# Mơ: chót đuôi ve vẩy, một chân trước giật nhẹ.
			var dream: float = _key(t, [Vector2(2.3, 0), Vector2(2.42, 1), Vector2(2.6, -0.5), Vector2(2.75, 0.7), Vector2(3.0, 0)])
			_leg(true, true, 5.0 * dream, 0.0)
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
				_neck(-34.0, 34.0)
				_turn("head", 27.0, 24.0 + 3.0 * stir, 12.0)
			if _rig != Specs.Rig.SERPENT and _rig != Specs.Rig.AQUATIC:
				for i: int in range(1, _tail_count() + 1):
					_turn("tail_%02d" % i, 0, (-27.0 - 3.0 * breath + (7.0 * dream if i > 3 else 0.0)) * _tail_part())
			if not serpent:
				# Lưng cuộn theo cổ và đuôi thành hình lưỡi liềm.
				_turn("chest", 3.0, 11.0 if _rig == Specs.Rig.HEAVY else 24.0)
			_flap(-22.0 + 3.0 * breath)
		"breathe":
			# Hít sâu ngửa cổ tới 0,35 s, vươn đầu phun từ 0,5 s, giữ và quét nhẹ tới 0,95 s rồi thu về.
			var fill: float = _key(t, [Vector2(0, 0), Vector2(0.28, 0.95), Vector2(0.37, 1), Vector2(0.5, 0), Vector2(1.2, 0)])
			var blow: float = _key(t, [Vector2(0.37, 0), Vector2(0.5, 1.08), Vector2(0.58, 1), Vector2(0.95, 0.94), Vector2(1.2, 0)])
			var tremble: float = sin(TAU * 11.0 * t) * _key(t, [Vector2(0.48, 0), Vector2(0.55, 1), Vector2(0.9, 1), Vector2(0.98, 0)])
			var sweep: float = _key(t, [Vector2(0.5, 0), Vector2(0.62, -1), Vector2(0.88, 1), Vector2(1.05, 0)])
			_lift = Vector3(0, 0.02 * fill - 0.035 * blow, -0.07 * fill + 0.07 * blow)
			_turn(_base(), 3.0 * fill - 2.0 * blow)
			_turn("spine_02" if serpent else "chest", 11.0 * fill - 4.0 * blow + 0.6 * tremble)
			# Cổ hạ bao nhiêu thì đầu ngẩng bấy nhiêu để luồng hơi đi ngang.
			_neck((26.0 if _rig != Specs.Rig.HEAVY else 14.0) * fill - 20.0 * blow, 4.0 * sweep)
			_turn("head", 14.0 * fill + 24.0 * blow + 1.2 * tremble, 4.0 * sweep)
			_flap(34.0 * fill - 10.0 * blow + 3.0 * tremble)
			_whip(t, 0.05, func(at: float) -> Vector2: return Vector2(10.0, 0) * _key(at, [Vector2(0, 0), Vector2(0.33, 1), Vector2(0.52, -0.9), Vector2(0.8, -0.3), Vector2(1.0, 0)]) + Vector2(0, 7.0 * sin(TAU * at * 1.6) * blow))
		"guard":
			# Thế thủ: hạ thấp trọng tâm, vai chùng, mắt không rời đối thủ, đuôi ve vẩy; hai nhịp thở gấp mỗi vòng.
			var breath: float = _breath(part * 2.0)
			var sway: float = sin(TAU * part)
			_lift = Vector3(0.028 * sway, -0.035 + 0.012 * breath, -0.03)
			_turn(_base(), 2.0, 2.0 * sway, 1.5 * sway)
			_turn("chest", -7.0 + 2.5 * breath, -2.0 * sway, -2.0 * sway)
			if _rig == Specs.Rig.HEAVY:
				# Loài giáp nặng cúi đầu chìa sừng.
				_neck(-13.0 + 1.5 * breath, -2.0 * sway)
				_turn("head", -5.0, -1.0 * sway, 1.5 * sway)
			elif feathered:
				# Chim rụt cổ về chữ S và xoè cánh doạ.
				_neck(17.0 - 2.0 * breath, -2.0 * sway)
				_turn("head", -9.0, -1.0 * sway, 3.0 * sway)
			else:
				_neck(-9.0 + 2.0 * breath, -2.0 * sway)
				_turn("head", 14.0 - 1.5 * breath, -1.0 * sway, 2.0 * sway)
			_flap((20.0 if feathered else 14.0) + 5.0 * breath)
			_whip(t, 0.12, func(at: float) -> Vector2: return Vector2(7.0, 15.0 * heavy * sin(TAU * at / 1.2)))
		"idle_sit":
			# Ngồi chơi: hông và lưng do dragon_feet.gd hạ xuống. Thở sâu, nhìn quanh lâu, có lúc nghiêng đầu nghe ngóng.
			var breath: float = _breath(part * 2.0)
			var gaze: float = _key(t, [Vector2(0.6, 0), Vector2(1.1, 1.05), Vector2(1.3, 1), Vector2(2.6, 0.95), Vector2(3.1, -0.85), Vector2(4.4, -0.8), Vector2(4.8, 0)])
			var tilt: float = _key(t, [Vector2(5.0, 0), Vector2(5.25, 1), Vector2(6.3, 0.95), Vector2(6.7, 0)])
			_lift = Vector3(0.012 * sin(TAU * part), 0.010 * breath, 0)
			_turn("spine_02" if serpent else "chest", 4.0 * breath * heavy, 8.0 * gaze * heavy)
			_neck(-2.5 * breath, 14.0 * gaze * heavy, 3.0 * tilt)
			_turn("head", 2.0 * breath - 3.0 * absf(gaze) + 4.0 * tilt, 20.0 * gaze * heavy, 4.0 * gaze - 16.0 * tilt * heavy)
			_whip(t, 0.2, func(at: float) -> Vector2: return Vector2(5.0 * sin(TAU * at / 1.75), 22.0 * heavy * sin(TAU * at / 3.5)))
			_flap(3.0 * breath)
		"dangle":
			# Bị nhấc bổng: chân quẫy so le, đuôi rủ và quất, cổ rướn, ngó xuống đất rồi ngó lên.
			var wriggle: float = sin(TAU * part)
			_turn(_base(), 6.0 + 3.0 * sin(TAU * part * 2), 7.0 * wriggle, 6.0 * sin(TAU * part + 0.8))
			_turn("spine_02" if serpent else "chest", 4.0, -9.0 * wriggle, -5.0 * sin(TAU * part + 0.8))
			_neck(-8.0 + 7.0 * sin(TAU * part), -5.0 * wriggle)
			_turn("head", -10.0 + 8.0 * sin(TAU * part - 0.5), -7.0 * wriggle, 7.0 * sin(TAU * part * 2 - 0.6))
			for left: bool in [true, false]:
				for front: bool in [true, false]:
					var kick: float = sin(TAU * (part * 2 + (0.0 if left else 0.5) + (0.3 if front else 0.0)))
					_leg(front, left, (14.0 if front else -14.0) + 20.0 * kick, -26.0 - 18.0 * kick, 8.0)
			_whip(t, 0.09, func(at: float) -> Vector2: return Vector2(-17.0 + 5.0 * sin(TAU * at / 0.6), 17.0 * sin(TAU * at / 1.2)))
			_flap(16.0 + 24.0 * sin(TAU * part * 3))
		"swim":
			# Bơi chó: thân ngập, đầu ngóc cao, chân đạp luân phiên, đuôi lái.
			_lift.y = 0.025 * sin(TAU * part * 2)
			_turn(_base(), 9.0 + 2.5 * sin(TAU * part * 2 - 0.6), 5.0 * sin(TAU * part), 5.0 * sin(TAU * part + 0.5))
			_turn("spine_02" if serpent else "chest", 3.0, -9.0 * sin(TAU * part), -5.0 * sin(TAU * part + 0.5))
			_neck(12.0 - 3.0 * sin(TAU * part * 2 - 1.0), 2.0 * sin(TAU * part))
			_turn("head", -10.0 - 2.0 * sin(TAU * part * 2 - 1.4), 2.0 * sin(TAU * part), 3.0 * sin(TAU * part))
			for left: bool in [true, false]:
				for front: bool in [true, false]:
					var stroke: float = part + (0.0 if left else 0.5) + (0.5 if front else 0.0)
					_leg(front, left, 6.0 + 38.0 * sin(TAU * stroke), -20.0 - 26.0 * maxf(cos(TAU * stroke), 0), 6.0)
			_whip(t, 0.07, func(at: float) -> Vector2: return Vector2(5.0, 19.0 * sin(TAU * at / 0.9)))
			_flap(14.0 + 10.0 * sin(TAU * part * 2))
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
