extends RefCounted
## Đặt bàn chân của từng loài xuống đất. Clip dùng chung của họ chỉ xoay khớp theo một khung mẫu, còn chân mỗi loài dài ngắn
## khác nhau: ở đây tính lại đùi và cẳng chân theo đúng khớp và đúng đế chân của loài, rồi ghi ra một thư viện riêng.
## Đi thì chân trụ lùi đều đúng bằng tốc độ thân, không trượt; đứng thì chân ghim tại chỗ dù thân nhún, lắc.

const Clips := preload("dragon_clips.gd")
const Import := preload("dragon_import.gd")
const Specs := preload("dragon_specs.gd")
const FPS: float = 30.0

const WALKS: PackedStringArray = ["walk", "walk_young", "walk_tired"]
const LYING: PackedStringArray = ["sleep", "sleep_left", "sleep_right", "defeat", "idle_lazy"]
## Clip có nhấc chân thì chân rời đất theo đúng phần nhấc đó; còn lại ghim hẳn.
const PLANTED: PackedStringArray = [
	"idle", "idle_restless", "eat", "work", "happy", "attack", "breathe", "hit", "play_pounce", "play_dodge", "shy_turn", "greet_bow",
	"parent_greet", "nose_touch", "yawn", "look_sky", "stretch", "beg_food", "evolve_pose", "alert", "hungry_sniff", "shake_dry", "reveal_roar",
]
## Phần của vòng bước mà một chân đứng trên đất, sải bước so với chiều cao khớp hông, và độ nhấc chân, theo họ.
const DUTY: float = 0.62
const STRIDE: PackedFloat32Array = [0.86, 0.82, 0.72, 0.0, 0.72, 0.62]
const LIFT: PackedFloat32Array = [0.10, 0.09, 0.075, 0.0, 0.13, 0.06]
## Độ: gót nhổ lên cuối nhịp trụ, mũi chân hếch lúc sắp chạm.
const PUSH_OFF: PackedFloat32Array = [24.0, 22.0, 16.0, 0.0, 34.0, 12.0]
const LAND: PackedFloat32Array = [9.0, 9.0, 6.0, 0.0, 14.0, 4.0]
## Khớp gối chỉ được giãn hoặc dồn tới mức này so với dáng nghỉ, kẻo rách da.
const REACH: Vector2 = Vector2(0.72, 1.14)
## Khi nằm, đùi chỉ gập chừng này so với clip chung, để bàn chân còn nằm trên đất.
const FOLDED: float = 0.35

class Leg:
	var title: String
	var upper: int
	var lower: int
	var front: bool
	var left: bool
	## Đế chân: các đỉnh sát đất, tính từ khớp gối.
	var sole: PackedVector3Array = []

var _skeleton: Skeleton3D
var _family: int
var _legs: Array[Leg] = []
var _base: int
var _points: PackedVector3Array
var _bones: PackedInt32Array
var _weights: PackedFloat32Array
var _binds: PackedInt32Array = []


## [param scene] là cảnh DRG_xxx.scn; trả về null với họ không chân.
func bake(scene: Node, family: int, shared: AnimationLibrary) -> AnimationLibrary:
	_family = family
	_skeleton = scene.get_node("Skeleton")
	_base = _skeleton.find_bone(Import.BASES[family])
	_read_body(_skeleton.get_node("Body") as MeshInstance3D)
	_find_legs()
	if _legs.is_empty():
		return null
	var made: AnimationLibrary = AnimationLibrary.new()
	for clip: String in shared.get_animation_list():
		var source: Animation = shared.get_animation(clip)
		# Clip do họa sĩ đưa vào GLB đã có tư thế riêng.
		if source.has_meta("from_glb") or not (WALKS.has(clip) or LYING.has(clip) or PLANTED.has(clip)):
			continue
		made.add_animation(clip, _changed(_plant(clip, source), source))
	return made


## Chỉ giữ các khớp khác clip chung; lúc chạy DragonModel ghép lại, nên tệp của mỗi loài nhỏ.
func _changed(made: Animation, source: Animation) -> Animation:
	var touched: PackedStringArray = []
	for leg: Leg in _legs:
		touched.append_array([str(_path(leg.upper)), str(_path(leg.lower))])
	for track: int in range(made.get_track_count() - 1, -1, -1):
		var path: NodePath = made.track_get_path(track)
		var same: int = source.find_track(path, made.track_get_type(track))
		if not touched.has(str(path)) and same >= 0 and (path != _path(_base) or not made.has_meta("lowered")):
			made.remove_track(track)
	return made


func _read_body(body: MeshInstance3D) -> void:
	var arrays: Array = body.mesh.surface_get_arrays(0)
	_points = arrays[Mesh.ARRAY_VERTEX]
	_bones = arrays[Mesh.ARRAY_BONES]
	_weights = arrays[Mesh.ARRAY_WEIGHTS]
	for bind: int in body.skin.get_bind_count():
		_binds.append(body.skin.get_bind_bone(bind))


func _find_legs() -> void:
	for tag: String in ["leg_fl", "leg_fr", "leg_hl", "leg_hr", "fin_fl", "fin_fr", "fin_hl", "fin_hr", "leg_l", "leg_r"]:
		var leg: Leg = Leg.new()
		leg.title = tag
		leg.upper = maxi(_skeleton.find_bone(tag + "_upper"), _skeleton.find_bone(tag + "_thigh"))
		leg.lower = maxi(_skeleton.find_bone(tag + "_lower"), _skeleton.find_bone(tag + "_shin"))
		if leg.upper < 0:
			continue
		leg.front = tag.contains("_f")
		leg.left = tag.ends_with("l")
		var knee: Vector3 = _skeleton.get_bone_global_rest(leg.lower).origin
		for i: int in _points.size():
			if _points[i].y > 0.04:
				continue
			for k: int in 4:
				if _binds[_bones[i * 4 + k]] == leg.lower and _weights[i * 4 + k] > 0.5:
					leg.sole.append(_points[i] - knee)
		if leg.sole.is_empty():
			leg.sole.append(Vector3(0, -knee.y, 0))
		_legs.append(leg)


func _plant(clip: String, source: Animation) -> Animation:
	var made: Animation = source.duplicate(true)
	var frames: int = maxi(1, roundi(source.length * FPS))
	var hips: int = made.find_track(_path(_base), Animation.TYPE_POSITION_3D)
	if LYING.has(clip):
		_lay_down(clip, made, hips)
		made.set_meta("lowered", true)
	var stride: float = 0.0
	if WALKS.has(clip):
		stride = STRIDE[_family] * _skeleton.get_bone_global_rest(_legs[-1].upper).origin.y
		# Tốc độ đi trên đất của clip này ở cỡ gốc; DragonModel dùng để chỉnh nhịp bước.
		made.set_meta("ground_speed", stride / (DUTY * source.length))
	for leg: Leg in _legs:
		var turn: int = made.find_track(_path(leg.upper), Animation.TYPE_ROTATION_3D)
		var bend: int = made.find_track(_path(leg.lower), Animation.TYPE_ROTATION_3D)
		for track: int in [turn, bend]:
			for key: int in range(made.track_get_key_count(track) - 1, -1, -1):
				made.track_remove_key(track, key)
		var shift: int = made.add_track(Animation.TYPE_POSITION_3D)
		made.track_set_path(shift, _path(leg.lower))
		for frame: int in frames + 1:
			var t: float = source.length * frame / frames
			var parent: Transform3D = _parent(made, leg, t)
			var pose: Array = _solve(clip, source, leg, t, parent, stride)
			made.rotation_track_insert_key(turn, t, pose[0])
			made.position_track_insert_key(shift, t, pose[1])
			made.rotation_track_insert_key(bend, t, pose[2])
	made.optimize(0.001, 0.005, 4)
	return made


## Trả về [xoay đùi, chỗ khớp gối trong hệ của đùi, xoay cẳng chân].
func _solve(clip: String, source: Animation, leg: Leg, t: float, parent: Transform3D, stride: float) -> Array:
	var joint: Vector3 = _skeleton.get_bone_rest(leg.upper).origin
	var bone: Vector3 = _skeleton.get_bone_rest(leg.lower).origin
	var home: Vector3 = _skeleton.get_bone_global_rest(leg.lower).origin
	var thigh: Quaternion = source.rotation_track_interpolate(source.find_track(_path(leg.upper), Animation.TYPE_ROTATION_3D), t)
	var shin: Quaternion = source.rotation_track_interpolate(source.find_track(_path(leg.lower), Animation.TYPE_ROTATION_3D), t)
	var turned: Quaternion = parent.basis.get_rotation_quaternion()
	var foot: Quaternion
	var goal: Vector3
	if WALKS.has(clip):
		# Pha như trong dragon_clips.gd: chân chạm đất ở pha 0,25.
		var phase: float = fposmod(t / source.length + (0.0 if leg.left else 0.5) + (0.25 if leg.front else 0.0) - 0.25, 1.0)
		var pitch: float
		var lift: float = 0.0
		goal = home
		if phase < DUTY:
			var u: float = phase / DUTY
			goal.z += stride * (0.5 - u)
			pitch = LAND[_family] * (1.0 - smoothstep(0.0, 0.14, u)) - PUSH_OFF[_family] * smoothstep(0.72, 1.0, u)
		else:
			var v: float = (phase - DUTY) / (1.0 - DUTY)
			goal.z += stride * (-0.5 + smoothstep(-0.12, 0.92, v) * 1.03 - 0.03 * smoothstep(0.9, 1.0, v) - smoothstep(-0.12, 0.92, 0.0) * 1.03 * (1.0 - v))
			lift = LIFT[_family] * sin(PI * pow(v, 0.8)) * (0.6 if clip == "walk_tired" else 1.25 if clip == "walk_young" else 1.0)
			pitch = lerpf(-PUSH_OFF[_family] * (1.0 + sin(PI * minf(v * 1.6, 1.0)) * 0.3), LAND[_family], smoothstep(0.15, 0.95, v))
		foot = Quaternion(Vector3.RIGHT, -deg_to_rad(pitch))
		goal.y = _ground(leg, foot) + lift
	elif LYING.has(clip):
		thigh = Quaternion.IDENTITY.slerp(thigh, FOLDED)
		var bent: Quaternion = turned * thigh * shin
		foot = Quaternion(bent * Vector3.UP, Vector3.UP) * bent
		goal = parent * (joint + thigh * bone)
		goal.y = _ground(leg, foot)
		var folded: Transform3D = parent * Transform3D(Basis(thigh), joint)
		return [thigh, folded.affine_inverse() * goal, (turned * thigh).inverse() * foot]
	else:
		# Phần nhấc chân đọc từ góc gập trong clip chung; thân nảy lên thì chân rời đất theo.
		var bent: float = maxf(rad_to_deg(thigh.get_angle()) - 6.0, 0.0) + 0.5 * rad_to_deg(shin.get_angle())
		var raised: float = smoothstep(7.0, 32.0, bent) if clip in ["happy", "work", "attack", "idle_restless", "play_pounce", "play_dodge", "beg_food", "shy_turn"] else 0.0
		var rise: float = maxf(0.0, parent.origin.y - _parent_rest(leg).y) if clip in ["happy", "play_pounce", "play_dodge"] else 0.0
		var free: Quaternion = turned * thigh * shin
		var loose: Vector3 = parent * (joint + thigh * bone)
		var share: float = clampf(raised, 0.0, 1.0)
		foot = Quaternion.IDENTITY.slerp(free, share * 0.6)
		goal = home.lerp(Vector3(loose.x, home.y, loose.z), share)
		goal.y = _ground(leg, foot) + rise + share * 0.07
	var hip: Vector3 = parent * joint
	var way: Vector3 = goal - hip
	var length: float = clampf(way.length(), bone.length() * REACH.x, bone.length() * REACH.y)
	if not is_equal_approx(length, way.length()):
		goal = hip + way.normalized() * length
		goal.y = maxf(goal.y, _ground(leg, foot))
		way = goal - hip
	thigh = Quaternion(bone.normalized(), (turned.inverse() * way).normalized())
	var upper: Transform3D = parent * Transform3D(Basis(thigh), joint)
	return [thigh, upper.affine_inverse() * goal, (turned * thigh).inverse() * foot]


## Độ cao của khớp gối để đế chân xoay [param foot] vừa chạm đất.
func _ground(leg: Leg, foot: Quaternion) -> float:
	var low: float = INF
	for point: Vector3 in leg.sole:
		low = minf(low, (foot * point).y)
	return -low


## Biến đổi của xương mang đùi: hông, hoặc ngực với chân trước.
func _parent(clip: Animation, leg: Leg, t: float) -> Transform3D:
	var out: Transform3D = Transform3D.IDENTITY
	var chain: PackedInt32Array = []
	var bone: int = _skeleton.get_bone_parent(leg.upper)
	while bone > 0:
		chain.append(bone)
		bone = _skeleton.get_bone_parent(bone)
	for i: int in range(chain.size() - 1, -1, -1):
		out *= _local(clip, chain[i], t)
	return out


func _parent_rest(leg: Leg) -> Vector3:
	return _skeleton.get_bone_global_rest(_skeleton.get_bone_parent(leg.upper)).origin


func _local(clip: Animation, bone: int, t: float) -> Transform3D:
	var rest: Vector3 = _skeleton.get_bone_rest(bone).origin
	var turn: int = clip.find_track(_path(bone), Animation.TYPE_ROTATION_3D)
	var move: int = clip.find_track(_path(bone), Animation.TYPE_POSITION_3D)
	return Transform3D(Basis(clip.rotation_track_interpolate(turn, t)) if turn >= 0 else Basis.IDENTITY, clip.position_track_interpolate(move, t) if move >= 0 else rest)


## Hạ hay nâng hông để bụng vừa chạm đất: clip chung hạ một mức cố định, có loài lún, có loài lơ lửng.
func _lay_down(clip: String, made: Animation, hips: int) -> void:
	var rest: float = _skeleton.get_bone_global_rest(_base).origin.y
	if clip == "defeat":
		var gap: float = _belly(made, made.length)
		var full: float = rest - made.position_track_interpolate(hips, made.length).y
		_scale_drop(made, hips, rest, (full + gap) / full)
		return
	var low: float = INF
	for i: int in 9:
		low = minf(low, _belly(made, made.length * i / 8.0))
	if clip == "idle_lazy":
		var full: float = rest - made.position_track_interpolate(hips, 0.0).y
		_scale_drop(made, hips, rest, (full + low) / full)
		return
	for key: int in made.track_get_key_count(hips):
		var at: Vector3 = made.track_get_key_value(hips, key)
		made.track_set_key_value(hips, key, at - Vector3(0, low, 0))


func _scale_drop(made: Animation, hips: int, rest: float, share: float) -> void:
	for key: int in made.track_get_key_count(hips):
		var at: Vector3 = made.track_get_key_value(hips, key)
		at.y = rest + (at.y - rest) * share
		made.track_set_key_value(hips, key, at)


## Điểm thấp nhất của thân, cổ, đầu và đuôi (không tính chân) ở giây [param t].
func _belly(clip: Animation, t: float) -> float:
	var poses: Array[Transform3D] = []
	for bone: int in _skeleton.get_bone_count():
		var above: int = _skeleton.get_bone_parent(bone)
		var local: Transform3D = _local(clip, bone, t)
		poses.append(poses[above] * local if above >= 0 else local)
	var legs: Dictionary[int, bool] = {}
	for leg: Leg in _legs:
		legs[leg.upper] = true
		legs[leg.lower] = true
	var moves: Array[Transform3D] = []
	for bone: int in _binds:
		moves.append(poses[bone] * _skeleton.get_bone_global_rest(bone).affine_inverse())
	var low: float = INF
	for i: int in _points.size():
		var y: float = 0.0
		var limb: bool = false
		for k: int in range(i * 4, i * 4 + 4):
			if _weights[k] > 0.0:
				limb = limb or legs.has(_binds[_bones[k]])
				y += (moves[_bones[k]] * _points[i]).y * _weights[k]
		if not limb:
			low = minf(low, y)
	return low


func _path(bone: int) -> NodePath:
	return NodePath("Skeleton:" + _skeleton.get_bone_name(bone))
