extends RefCounted
## Chuyển động của rồng không chân, theo cách rắn thật cử động. Mỗi clip vẽ một đường cong cho cả thân rồi mới suy ra góc
## từng đốt, vì cộng góc lẻ cho mười bốn đốt đang cuộn thì không ra dáng trườn.
## - Trườn: thân đi theo đường uốn đều (đường serpenoid của Hirose), đốt sau đi đúng vệt đốt trước nên không trượt ngang.
## - Thế thủ: thân cuộn làm đế, cổ rút về thành chữ S, đầu chĩa thẳng vào đối thủ.
## - Ra đòn: chữ S bung thẳng ra trước trong khoảng một phần mười giây rồi rút về.
## - Bay: cả thân uốn sóng ngang lẫn dọc trên không.

const FPS: float = 30.0
const CLIPS: PackedStringArray = ["walk", "walk_young", "walk_tired", "fly", "happy", "swim", "dangle", "guard", "idle_sit", "attack", "breathe", "hit", "defeat"]
## Góc uốn lớn nhất (radian) và độ dài một nhịp uốn tính dọc thân.
const BEND: float = 1.1
const WAVE: float = 1.7
## Phần quãng đường tiến thẳng trên quãng đường dọc thân, bằng J0(BEND).
const FORWARD: float = 0.7196

const REAR: PackedStringArray = ["spine_04", "spine_05", "spine_06", "spine_07", "spine_08", "spine_09", "spine_10", "spine_11", "spine_12", "spine_13", "spine_14", "tip"]
const FRONT: PackedStringArray = ["spine_04", "spine_03", "spine_02", "spine_01", "head"]

## Cả thân ở một thời điểm.
class Pose:
	var base: Vector3
	## Hướng của gốc cổ (radian, sang trái là dương).
	var heading: float = 0.0
	## Bốn đoạn cổ từ dưới lên: độ ngẩng so với mặt đất và hướng (độ).
	var rise: Vector4
	var turn: Vector4
	## Đầu: (ngẩng, quay trái, nghiêng phải) so với phương ngang, tính bằng độ.
	var head: Vector3
	## Đích của các đốt sau, theo thứ tự REAR bỏ gốc.
	var rear: PackedVector3Array = []
	## Khi trườn: vệt của thân, từ quãng lùi dọc thân (mét) ra chỗ nằm. Có vệt thì mọi đốt phải nằm đúng trên đó.
	var track: Callable

var _skeleton: Skeleton3D
var _rear: PackedInt32Array = []
var _front: PackedInt32Array = []
## Chỗ nghỉ trong hệ của cả con, và khoảng cách dọc thân từ gốc tới từng đốt sau.
var _home: PackedVector3Array = []
var _along: PackedFloat32Array = []
## Bán kính thân ở từng đốt: thân nằm trên đất thì tâm đốt cao chừng này.
var _thick: PackedFloat32Array = []
## Dáng cổ khi nghỉ.
var _rise: Vector4
var _turn: Vector4


func open(skeleton: Skeleton3D, points: PackedVector3Array, owners: PackedInt32Array) -> void:
	_skeleton = skeleton
	var lows: Dictionary[int, float] = {}
	for i: int in points.size():
		lows[owners[i]] = minf(lows.get(owners[i], INF) as float, points[i].y)
	var total: float = 0.0
	for i: int in REAR.size():
		var bone: int = skeleton.find_bone(REAR[i])
		_rear.append(bone)
		_home.append(skeleton.get_bone_global_rest(bone).origin)
		if i > 0:
			total += _home[i].distance_to(_home[i - 1])
		_along.append(total)
		_thick.append(clampf(_home[i].y - (lows.get(bone, 0.0) as float), 0.03, _home[0].y))
	for title: String in FRONT:
		_front.append(skeleton.find_bone(title))
	for i: int in 4:
		var way: Vector3 = _place(_front[i + 1]) - _place(_front[i])
		_rise[i] = rad_to_deg(atan2(way.y, Vector2(way.x, way.z).length()))
		_turn[i] = rad_to_deg(atan2(way.x, way.z))


func _place(bone: int) -> Vector3:
	return _skeleton.get_bone_global_rest(bone).origin


func has(clip: String) -> bool:
	return CLIPS.has(clip)


## Vẽ lại [param clip] cho riêng con này. Độ dài, vòng lặp và mắt giữ như [param source].
func make(clip: String, source: Animation) -> Animation:
	var made: Animation = Animation.new()
	made.length = source.length
	made.loop_mode = source.loop_mode
	if clip.begins_with("walk"):
		made.set_meta("ground_speed", WAVE * FORWARD / source.length)
	elif clip == "fly":
		made.set_meta("ground_speed", 1.7)
	var tracks: Dictionary[int, int] = {}
	for bone: int in _skeleton.get_bone_count():
		if _skeleton.get_bone_name(bone).begins_with("spine_") or bone == _front[-1]:
			tracks[bone] = made.add_track(Animation.TYPE_ROTATION_3D)
			made.track_set_path(tracks[bone], NodePath("Skeleton:" + _skeleton.get_bone_name(bone)))
	var body: int = made.add_track(Animation.TYPE_POSITION_3D)
	made.track_set_path(body, NodePath("Skeleton:" + REAR[0]))
	var frames: int = roundi(source.length * FPS)
	for frame: int in frames + 1:
		var t: float = source.length * frame / frames
		var pose: Pose = _rest()
		_draw(clip, t, t / source.length, pose)
		var turns: Dictionary[int, Quaternion] = _fit(pose)
		for bone: int in turns:
			made.rotation_track_insert_key(tracks[bone], t, turns[bone])
		made.position_track_insert_key(body, t, pose.base)
	made.optimize(0.002, 0.012, 3)
	return made


func _rest() -> Pose:
	var pose: Pose = Pose.new()
	pose.base = _home[0]
	pose.rise = _rise
	pose.turn = _turn
	pose.rear = _home.slice(1)
	return pose


func _draw(clip: String, t: float, part: float, pose: Pose) -> void:
	match clip:
		"walk", "walk_young", "walk_tired":
			_crawl(pose, part, 0.0)
			var tired: float = 1.0 if clip == "walk_tired" else 0.0
			# Đầu ngóc cao, giữ thẳng hướng đi dù thân uốn; mệt thì sát đất.
			pose.rise = Vector4(40, 52, 36, 8).lerp(Vector4(12, 16, 12, 2), tired) + Vector4(3, 3, 2, 0) * sin(TAU * part * 2.0)
			pose.head = Vector3(3.0 * sin(TAU * part * 2.0 - 0.8) - 6.0 * tired, 0, 3.0 * sin(TAU * part))
		"swim":
			_crawl(pose, part, 0.0)
			pose.rise = Vector4(30, 56, 40, 12)
			pose.head = Vector3(2.0 * sin(TAU * part * 2.0), 0, 0)
		"fly":
			_crawl(pose, part, 1.0)
			pose.base.y += 0.72 + 0.09 * sin(TAU * part)
			pose.rise = Vector4(22, 34, 26, 6) + Vector4(9, 7, 4, 0) * cos(TAU * part)
			pose.head = Vector3(5.0 * sin(TAU * part - 1.2), 0, 5.0 * sin(TAU * part))
		"happy":
			# Mừng thì xổ vòng cuộn, nhấc mình uốn lượn một vòng rồi đáp xuống.
			var up: float = _ramp(t, [Vector2(0.05, 0), Vector2(0.5, 1), Vector2(0.95, 1), Vector2(1.45, 0)])
			var air: Pose = _rest()
			_crawl(air, part * 2.0, 0.4)
			for i: int in pose.rear.size():
				pose.rear[i] = pose.rear[i].lerp(air.rear[i] - air.base + pose.base, up * 0.6)
			pose.base += Vector3(0.09 * sin(TAU * part * 2.0) * up, 0.3 * up - 0.03 * sin(PI * minf(t / 0.15, 1.0)), 0)
			for i: int in pose.rear.size():
				pose.rear[i].y += 0.3 * up
			pose.turn += Vector4(16, 6, -14, 0) * sin(TAU * part * 2.0) * up
			pose.head = Vector3(9.0 * up, 0, 12.0 * sin(TAU * part * 2.0 - 0.6) * up)
		"dangle":
			# Bị nhấc ở cổ: cả thân buông thõng, chót đuôi quẫy cong lên.
			var last: Vector3 = pose.base
			for i: int in range(1, REAR.size()):
				var far: float = _along[i] / _along[-1]
				var side: float = sin(TAU * (part - far * 0.9)) * (0.25 + 0.75 * far)
				var fore: float = 0.35 * cos(TAU * (part - far * 0.7)) - 0.55 + 1.5 * smoothstep(0.55, 1.0, far)
				last += Vector3(side, -1.0, fore).normalized() * (_along[i] - _along[i - 1])
				pose.rear[i - 1] = last
			pose.rise = Vector4(74, 66, 40, 4) + Vector4(4, 6, 8, 0) * sin(TAU * part)
			pose.turn = Vector4(-6, -9, -5, 0) * sin(TAU * part)
			pose.head = Vector3(-10.0 + 8.0 * sin(TAU * part - 0.5), -8.0 * sin(TAU * part), 7.0 * sin(TAU * part * 2.0))
		"guard":
			_guard(pose, 1.0, part)
		"idle_sit":
			# Thong thả: vòng cuộn làm đế, cổ dựng cao đu đưa, đầu nhìn quanh.
			_guard(pose, 0.55, part)
			pose.turn += Vector4(5, 9, 11, 8) * sin(TAU * part)
			pose.head += Vector3(2.0 * sin(TAU * part * 2.0), 16.0 * sin(TAU * part - 0.5), 7.0 * sin(TAU * part * 2.0 + 0.6))
		"attack":
			# Thu mình tới 0,38 s, bung ra trúng đích ở 0,5 s, giữ một thoáng rồi rút về cuộn.
			var back: float = _ramp(t, [Vector2(0, 0), Vector2(0.26, 0.95), Vector2(0.4, 1), Vector2(0.5, 0), Vector2(1, 0)])
			var lunge: float = _ramp(t, [Vector2(0.39, 0), Vector2(0.5, 1.06), Vector2(0.58, 1), Vector2(0.82, 0.05), Vector2(1, 0)])
			_guard(pose, back * 1.25, 0.0)
			_lunge(pose, lunge, Vector4(24, 14, 6, 0), 0.34)
			pose.head += Vector3(10.0 * back - 4.0 * lunge, 0, 8.0 * lunge * (1.0 - lunge) * 4.0)
			# Chót đuôi quất ngược để giữ thăng bằng.
			_wag(pose, 0.22 * lunge - 0.12 * back)
		"breathe":
			var fill: float = _ramp(t, [Vector2(0, 0), Vector2(0.28, 0.95), Vector2(0.37, 1), Vector2(0.5, 0), Vector2(1.2, 0)])
			var blow: float = _ramp(t, [Vector2(0.37, 0), Vector2(0.5, 1.06), Vector2(0.58, 1), Vector2(0.95, 0.94), Vector2(1.2, 0)])
			var sweep: float = _ramp(t, [Vector2(0.5, 0), Vector2(0.62, -1), Vector2(0.88, 1), Vector2(1.05, 0)])
			var tremble: float = sin(TAU * 11.0 * t) * _ramp(t, [Vector2(0.48, 0), Vector2(0.55, 1), Vector2(0.9, 1), Vector2(0.98, 0)])
			_guard(pose, fill, 0.0)
			_lunge(pose, blow * 0.75, Vector4(56, 44, 16, 2), 0.12)
			pose.head += Vector3(16.0 * fill + 2.0 * blow + 1.2 * tremble, 7.0 * sweep, 0)
			_wag(pose, 0.1 * sin(TAU * t * 1.6) * blow)
		"hit":
			# Giật lùi như rắn bị chạm: cổ rụt về chữ S, đầu bật lên.
			var flinch: float = _ramp(t, [Vector2(0, 0), Vector2(0.07, 1), Vector2(0.2, 0.25), Vector2(0.3, 0)])
			_guard(pose, flinch * 0.8, 0.0)
			pose.base.z -= 0.05 * flinch
			pose.head += Vector3(16, 11, 12) * flinch
			_wag(pose, 0.12 * flinch)
		"defeat":
			# Vươn lên lảo đảo, rồi cổ đổ dài ra trước, các vòng cuộn xổ ra.
			var sway: float = _ramp(t, [Vector2(0, 0), Vector2(0.16, 1), Vector2(0.36, -0.8), Vector2(0.55, 0)])
			var fall: float = _ramp(t, [Vector2(0.3, 0), Vector2(0.78, 1.0), Vector2(0.86, 0.95), Vector2(0.96, 1), Vector2(1.2, 1)])
			var loose: float = _ramp(t, [Vector2(0.4, 0), Vector2(1.15, 1), Vector2(1.2, 1)])
			var limp: Pose = _rest()
			_crawl(limp, 0.1, 0.0)
			for i: int in pose.rear.size():
				pose.rear[i] = pose.rear[i].lerp(limp.rear[i], loose * 0.55)
			pose.rise = pose.rise.lerp(Vector4(-6, -13, -14, -6), fall)
			pose.turn = pose.turn.lerp(Vector4(12, 40, 62, 40), fall) + Vector4(3, 5, 7, 5) * sway
			pose.head = Vector3(-4.0 * fall, 10.0 * sway + 26.0 * fall, 9.0 * sway + 20.0 * fall)


## Thân trên đường uốn, trôi về sau đúng một nhịp mỗi vòng. [param air] thì thêm sóng dọc như rồng bay.
func _crawl(pose: Pose, part: float, air: float) -> void:
	var at: float = WAVE * part
	var here: Vector2 = _path(at)
	# Trung bình quãng tiến được trừ đi, nên con rồng ở yên một chỗ trong hệ của chính nó.
	pose.base = Vector3(here.x, _home[0].y, _home[0].z + here.y - FORWARD * at)
	pose.heading = _heading(at) * 0.6
	var from: float = _home[0].z - FORWARD * at
	pose.track = func(back: float) -> Vector2: return _path(at - back) + Vector2(0, from)
	var bend: float = rad_to_deg(_heading(at))
	pose.turn = Vector4(bend * 0.75, bend * 0.4, bend * 0.1, -bend * 0.05)
	for i: int in range(1, REAR.size()):
		var spot: Vector2 = _path(at - _along[i])
		var high: float = _thick[i]
		if air > 0.0:
			var far: float = _along[i] / _along[-1]
			high = _home[0].y + air * (0.72 + (0.10 + 0.20 * far) * sin(TAU * (part - far * 1.15)) + 0.10 * far)
		pose.rear[i - 1] = Vector3(spot.x, high, _home[0].z + spot.y - FORWARD * at)


static func _heading(along: float) -> float:
	return BEND * cos(TAU * along / WAVE)


## Điểm trên đường uốn sau [param along] mét: (sang trái, tiến tới).
static func _path(along: float) -> Vector2:
	var steps: int = maxi(8, ceili(absf(along) / 0.04))
	var out: Vector2 = Vector2.ZERO
	for i: int in steps:
		var angle: float = _heading(along * (i + 0.5) / steps)
		out += Vector2(sin(angle), cos(angle)) * (along / steps)
	return out


## Cổ rút thành chữ S trên vòng cuộn, đầu ngang tầm mắt đối thủ, lắc lư dò xét.
func _guard(pose: Pose, share: float, part: float) -> void:
	var sway: float = sin(TAU * part)
	pose.rise = pose.rise.lerp(Vector4(96, 118, 34, -4), share)
	pose.turn = pose.turn.lerp(Vector4(26.0 + 5.0 * sway, -10.0 + 7.0 * sway, -20.0 - 8.0 * sway, -4.0 * sway), share)
	pose.head += Vector3(1.5 * sin(TAU * part * 2.0), -2.0 * sway, 3.0 * sway) * share
	pose.base += Vector3(0.015 * sway, 0.006 * sin(TAU * part * 2.0), -0.05) * share
	# Các vòng cuộn siết lại làm đế, chót đuôi rung cảnh cáo.
	for i: int in pose.rear.size():
		var tight: Vector3 = pose.rear[i]
		tight.x *= 0.93
		tight.z = lerpf(tight.z, -0.2, 0.07)
		pose.rear[i] = pose.rear[i].lerp(tight, share)
	pose.rear[-1] += Vector3(0.05 * sin(TAU * part * 9.0), 0.10, 0) * share


## Cổ bung thẳng ra trước tới độ ngẩng [param rise], gốc thân chồm theo [param reach] mét.
func _lunge(pose: Pose, share: float, rise: Vector4, reach: float) -> void:
	pose.rise = pose.rise.lerp(rise, share)
	pose.turn = pose.turn.lerp(Vector4.ZERO, share)
	pose.base.z += reach * share


## Đuôi đánh sang bên, càng về chót càng mạnh.
func _wag(pose: Pose, amount: float) -> void:
	for i: int in range(5, pose.rear.size()):
		var far: float = (i - 4.0) / (pose.rear.size() - 5.0)
		pose.rear[i] += Vector3(-amount * far, 0, amount * far * 0.6)


static func _ramp(t: float, keys: Array[Vector2]) -> float:
	for i: int in range(1, keys.size()):
		if t <= keys[i].x:
			return lerpf(keys[i - 1].y, keys[i].y, smoothstep(keys[i - 1].x, keys[i].x, t))
	return keys[-1].y


## Góc xoay của từng đốt để thân đi theo [param pose].
func _fit(pose: Pose) -> Dictionary[int, Quaternion]:
	var turned: Dictionary[int, Quaternion] = {}
	var out: Dictionary[int, Quaternion] = {}
	# Gốc thân nối cổ nhìn ra trước với đốt sau, nên chỉ xoay theo nửa đường.
	var base: int = _rear[0]
	var front: Quaternion = Quaternion(Vector3.UP, pose.heading)
	var behind: Quaternion = _lay(_home[1] - _home[0], pose.rear[0] - pose.base)
	turned[base] = front.slerp(behind, 0.75 if pose.track.is_valid() else 0.45)
	out[base] = turned[base]
	var at: Vector3 = pose.base
	var back: float = _along[1]
	for i: int in range(1, _rear.size() - 1):
		var above: Quaternion = turned[_rear[i - 1]]
		at += above * (_home[i] - _home[i - 1])
		var goal: Vector3 = pose.rear[i]
		if pose.track.is_valid():
			# Lần theo vệt tới khi cách đốt này đúng một đốt.
			var spot: Vector2 = pose.track.call(back)
			while spot.distance_to(Vector2(at.x, at.z)) < _along[i + 1] - _along[i] and back < _along[-1] + 0.5:
				back += 0.01
				spot = pose.track.call(back)
			goal = Vector3(spot.x, goal.y, spot.y)
		turned[_rear[i]] = _lay(_home[i + 1] - _home[i], goal - at)
		out[_rear[i]] = above.inverse() * turned[_rear[i]]
	for i: int in range(1, 4):
		var bone: int = _front[i]
		var rest: Vector3 = _place(_front[i + 1]) - _place(bone)
		var yaw: float = deg_to_rad(pose.turn[i])
		var high: float = deg_to_rad(pose.rise[i])
		var way: Vector3 = Quaternion(Vector3.UP, yaw) * Vector3(0, sin(high), cos(high))
		var hinge: Vector3 = Quaternion(Vector3.UP, yaw) * Vector3.RIGHT
		var from: Vector3 = Quaternion(Vector3.UP, deg_to_rad(_turn[i])) * Vector3.RIGHT
		turned[bone] = _aim(rest, from, way, hinge)
		out[bone] = turned[_front[i - 1]].inverse() * turned[bone]
	var head: Quaternion = Quaternion.from_euler(Vector3(-pose.head.x, pose.head.y, pose.head.z) * (PI / 180.0))
	out[_front[4]] = turned[_front[3]].inverse() * head
	return out


## Đốt nằm theo hướng [param to], lưng luôn ở trên.
static func _lay(from: Vector3, to: Vector3) -> Quaternion:
	if to.length_squared() < 0.000001:
		return Quaternion.IDENTITY
	return _aim(from, Vector3.UP.cross(from), to, Vector3.UP.cross(to))


static func _aim(from: Vector3, from_hinge: Vector3, to: Vector3, to_hinge: Vector3) -> Quaternion:
	return (_frame(to, to_hinge) * _frame(from, from_hinge).transposed()).get_rotation_quaternion()


static func _frame(way: Vector3, hinge: Vector3) -> Basis:
	var y: Vector3 = way.normalized()
	var x: Vector3 = hinge - y * hinge.dot(y)
	x = x.normalized() if x.length_squared() > 0.0001 else y.cross(Vector3.BACK).normalized()
	return Basis(x, y, x.cross(y))
