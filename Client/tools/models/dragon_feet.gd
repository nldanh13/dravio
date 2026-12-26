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
## Chân không chạm đất, để nguyên.
const AIRBORNE: PackedStringArray = ["dangle", "swim"]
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
## Khi nằm, chân co gọn dưới thân nên đùi được dồn ngắn hơn hẳn.
const TUCKED: float = 0.38
const SOFT: float = 0.07
## Chỗ bàn chân khi nằm so với khi đứng (ra ngoài, lên trước), theo chiều cao khớp hông: chân trước rồi chân sau.
const CURLED: PackedVector2Array = [Vector2(0.10, 0.62), Vector2(0.26, 0.42)]
const SPRAWLED: PackedVector2Array = [Vector2(0.14, 0.34), Vector2(0.14, -0.30)]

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
## Đỉnh của từng phần thân, và những khớp đã sửa trong clip đang làm.
var _parts: Dictionary[String, PackedInt32Array] = {}
var _touched: Dictionary[int, bool] = {}


## [param scene] là cảnh DRG_xxx.scn. Họ rắn không có chân nên chỉ đặt lại các dáng nằm.
func bake(scene: Node, family: int, shared: AnimationLibrary) -> AnimationLibrary:
	open(scene, family)
	var made: AnimationLibrary = AnimationLibrary.new()
	for clip: String in shared.get_animation_list():
		var source: Animation = shared.get_animation(clip)
		# Clip do họa sĩ đưa vào GLB đã có tư thế riêng.
		if source.has_meta("from_glb") or AIRBORNE.has(clip):
			continue
		var fitted: Animation = _changed(_plant(clip, source))
		if fitted.get_track_count() > 0:
			made.add_animation(clip, fitted)
	return made


## Chỉ giữ các khớp khác clip chung; lúc chạy DragonModel ghép lại, nên tệp của mỗi loài nhỏ.
func _changed(made: Animation) -> Animation:
	for track: int in range(made.get_track_count() - 1, -1, -1):
		var bone: int = _skeleton.find_bone(made.track_get_path(track).get_subname(0))
		if not _touched.has(bone):
			made.remove_track(track)
	return made


## Đọc khớp và lưới của [param scene].
func open(scene: Node, family: int) -> void:
	_family = family
	_skeleton = scene.get_node("Skeleton")
	_base = _skeleton.find_bone(Import.BASES[family])
	_read_body(_skeleton.get_node("Body") as MeshInstance3D)
	_find_legs()
	_sort_parts()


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
			if _points[i].y > 0.1:
				continue
			for k: int in 4:
				if _binds[_bones[i * 4 + k]] in [leg.lower, leg.upper] and _weights[i * 4 + k] > 0.5:
					leg.sole.append(_points[i] - knee)
		if leg.sole.is_empty():
			leg.sole.append(Vector3(0, -knee.y, 0))
		_legs.append(leg)


func _plant(clip: String, source: Animation) -> Animation:
	var made: Animation = source.duplicate(true)
	var frames: int = maxi(1, roundi(source.length * FPS))
	var hips: int = made.find_track(_path(_base), Animation.TYPE_POSITION_3D)
	_touched.clear()
	if LYING.has(clip):
		_lay_down(clip, made, hips)
	elif clip == "eat":
		_reach_food(made)
	_keep_above(made)
	var stride: float = 0.0
	if WALKS.has(clip) and not _legs.is_empty():
		stride = STRIDE[_family] * _skeleton.get_bone_global_rest(_legs[-1].upper).origin.y
		# Tốc độ đi trên đất của clip này ở cỡ gốc; DragonModel dùng để chỉnh nhịp bước.
		made.set_meta("ground_speed", stride / (DUTY * source.length))
	for leg: Leg in _legs if WALKS.has(clip) or LYING.has(clip) or PLANTED.has(clip) else [] as Array[Leg]:
		var turn: int = made.find_track(_path(leg.upper), Animation.TYPE_ROTATION_3D)
		var bend: int = made.find_track(_path(leg.lower), Animation.TYPE_ROTATION_3D)
		for track: int in [turn, bend]:
			for key: int in range(made.track_get_key_count(track) - 1, -1, -1):
				made.track_remove_key(track, key)
		_touched[leg.upper] = true
		_touched[leg.lower] = true
		var shift: int = made.add_track(Animation.TYPE_POSITION_3D)
		made.track_set_path(shift, _path(leg.lower))
		for frame: int in frames + 1:
			var t: float = source.length * frame / frames
			var parent: Transform3D = _parent(made, leg, t)
			var sunk: float = 0.0
			if LYING.has(clip):
				sunk = clampf((_skeleton.get_bone_global_rest(_base).origin.y - made.position_track_interpolate(hips, t).y) / _drop, 0.0, 1.0)
			var pose: Array = _solve(clip, source, leg, t, parent, stride, sunk)
			made.rotation_track_insert_key(turn, t, pose[0])
			made.position_track_insert_key(shift, t, pose[1])
			made.rotation_track_insert_key(bend, t, pose[2])
	made.optimize(0.002, 0.012, 3)
	return made


## Trả về [xoay đùi, chỗ khớp gối trong hệ của đùi, xoay cẳng chân].
func _solve(clip: String, source: Animation, leg: Leg, t: float, parent: Transform3D, stride: float, sunk: float) -> Array:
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
		# Nằm ngủ thì co chân dưới bụng, gục thì xoài ra; bàn chân luôn úp xuống đất.
		var tall: float = _skeleton.get_bone_global_rest(leg.upper).origin.y
		var shift: Vector2 = (SPRAWLED if clip == "defeat" else CURLED)[0 if leg.front else 1] * tall * sunk
		foot = Quaternion.IDENTITY
		goal = home + Vector3(shift.x * (1.0 if leg.left else -1.0), 0, shift.y)
		goal.y = _ground(leg, foot)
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
	var length: float = clampf(way.length(), bone.length() * (TUCKED if LYING.has(clip) else REACH.x), bone.length() * REACH.y)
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


## Độ hạ hông của dáng nằm đang làm.
var _drop: float = 1.0


## Mỗi đỉnh thuộc phần thân của xương giữ nó chặt nhất.
func _sort_parts() -> void:
	var owners: PackedStringArray = []
	for bone: int in _skeleton.get_bone_count():
		owners.append(_part_of(bone))
	for part: String in ["trunk", "neck", "tail", "wings", "legs"]:
		_parts[part] = PackedInt32Array()
	for i: int in _points.size():
		var best: int = i * 4
		for k: int in range(i * 4 + 1, i * 4 + 4):
			if _weights[k] > _weights[best]:
				best = k
		var part: String = owners[_binds[_bones[best]]]
		# Da gốc chân cũng bám hông và ngực. Bụng chỉ tính dải giữa thân.
		if part == "trunk" and not _legs.is_empty() and absf(_points[i].x) > 0.09:
			part = "legs"
		_parts[part].append(i)


func _part_of(bone: int) -> String:
	var at: int = bone
	while at > 0:
		var title: String = _skeleton.get_bone_name(at)
		if title.begins_with("wing_"):
			return "wings"
		if title.begins_with("leg_") or title.begins_with("fin_"):
			return "legs"
		if title.begins_with("tail_") or title >= "spine_09" and title <= "spine_14":
			return "tail"
		if title == "neck_01" or title in ["spine_01", "spine_02", "spine_03"]:
			return "neck"
		at = _skeleton.get_bone_parent(at)
	return "trunk"


## Clip chung hạ hông một mức cố định, có loài lún, có loài lơ lửng. Ở đây hạ tới khi bụng vừa chạm đất,
## rồi nâng hoặc hạ cổ, đuôi và cánh để từng phần cũng nằm lên mặt đất.
func _lay_down(clip: String, made: Animation, hips: int) -> void:
	var rest: float = _skeleton.get_bone_global_rest(_base).origin.y
	var end: float = made.length if clip == "defeat" else 0.0
	_touched[_base] = true
	# Bụng mềm lún thêm một chút thì mới ra dáng nằm hẳn chứ không phải khuỵu chân.
	var gap: float = INF
	for i: int in 5:
		gap = minf(gap, _low(made, made.length * i / 4.0 if clip != "defeat" else end, "trunk"))
	var full: float = rest - made.position_track_interpolate(hips, end).y
	if not _legs.is_empty():
		gap += SOFT
	_drop = maxf(full + gap, 0.001)
	for key: int in made.track_get_key_count(hips):
		var at: Vector3 = made.track_get_key_value(hips, key)
		# Lúc ngã thì chỉnh dần theo đà ngã.
		at.y -= gap * (clampf((rest - at.y) / full, 0.0, 1.0) if clip == "defeat" and full > 0.02 else smoothstep(0.4, 0.8, made.track_get_key_time(hips, key)) if clip == "defeat" else 1.0)
		made.track_set_key_value(hips, key, at)
	var share: Callable = func(t: float) -> float: return smoothstep(0.35, 0.86, t) if clip == "defeat" else 1.0
	# Nằm nghỉ mà còn thức thì đầu vẫn ngẩng, chỉ không được chạm đất.
	_settle(made, end, "neck", share, clip != "idle_lazy")
	_settle(made, end, "tail", share, true)
	_settle(made, end, "wings", share, false)


## Cúi ăn thì mõm vừa tới đất, dù cổ dài hay ngắn.
func _reach_food(made: Animation) -> void:
	var neck: int = _joints("neck")[0]
	var track: int = made.find_track(_path(neck), Animation.TYPE_ROTATION_3D)
	var deepest: float = made.rotation_track_interpolate(track, 0.75).get_angle()
	var keep: Animation = made.duplicate()
	_settle(made, 0.75, "neck", func(t: float) -> float:
		return smoothstep(0.1, 1.0, keep.rotation_track_interpolate(track, t).get_angle() / deepest) if t < 1.3 else 0.0, true)


func _joints(part: String) -> PackedInt32Array:
	var out: PackedInt32Array = []
	for title: String in {
		"neck": ["neck_01", "spine_03", "spine_02", "spine_01"], "tail": ["tail_01", "tail_02", "tail_03", "tail_04", "spine_09", "spine_10", "spine_11", "spine_12"],
		"wings": ["wing_l_upper", "wing_r_upper"]}[part] as Array:
		if _skeleton.find_bone(title) >= 0:
			out.append(_skeleton.find_bone(title))
	return out


## Tìm góc gập thêm nhỏ nhất để điểm thấp nhất của [param part] ở giây [param at] vừa chạm đất, rồi cộng vào cả clip theo [param share].
## [param touch] false thì chỉ nâng phần đang lún.
func _settle(made: Animation, at: float, part: String, share: Callable, touch: bool) -> void:
	var joints: PackedInt32Array = _joints(part)
	if joints.is_empty() or _parts[part].is_empty():
		return
	var best: float = 0.0
	var least: float = INF
	for step: int in range(-22, 23):
		var angle: float = step * 2.0
		if not touch and angle < 0.0:
			continue
		var low: float = _low(made, at, part, joints, angle)
		var cost: float = (-low * 6.0 if low < 0.0 else low if touch else 0.0) + absf(angle) * 0.0006
		if cost < least:
			least = cost
			best = angle
	if not is_zero_approx(best):
		_add_bend(made, part, func(t: float) -> float: return best * (share.call(t) as float))


## Đuôi dài, râu hay cánh rủ của vài loài quệt xuống đất ở giữa clip: chỗ nào lún thì nâng phần đó lên vừa đủ.
func _keep_above(made: Animation) -> void:
	var loops: bool = made.loop_mode != Animation.LOOP_NONE
	var count: int = maxi(3, ceili(made.length * 10.0))
	for part: String in ["neck", "tail", "wings"]:
		var joints: PackedInt32Array = _joints(part)
		if joints.is_empty() or _parts[part].is_empty():
			continue
		var needed: PackedFloat32Array = []
		var most: float = 0.0
		for i: int in count + 1:
			var t: float = made.length * i / count
			var low: float = _low(made, t, part)
			var angle: float = 0.0
			var found: float = 0.0
			var least: float = low
			while least < -0.008 and angle < (36.0 if part == "tail" else 60.0):
				angle += 3.0
				low = _low(made, t, part, joints, angle)
				if low > least:
					least = low
					found = angle
			needed.append(found)
			most = maxf(most, found)
		if most <= 0.0:
			continue
		# Nâng sớm và hạ muộn một nhịp cho êm.
		var eased: PackedFloat32Array = []
		for i: int in count + 1:
			var before: int = posmod(i - 1, count) if loops else maxi(i - 1, 0)
			var after: int = posmod(i + 1, count) if loops else mini(i + 1, count)
			eased.append(maxf(needed[i], (needed[before] + needed[after]) * 0.5))
		if loops:
			eased[count] = eased[0]
		_add_bend(made, part, func(t: float) -> float:
			var at: float = clampf(t / made.length, 0.0, 1.0) * count
			var i: int = mini(int(at), count - 1)
			return lerpf(eased[i], eased[i + 1], smoothstep(0.0, 1.0, at - i)))


## Cộng góc [param angle] (giây -> độ) vào mọi khớp của [param part].
func _add_bend(made: Animation, part: String, angle: Callable) -> void:
	var joints: PackedInt32Array = _joints(part)
	for joint: int in joints.size() + (1 if part == "neck" else 0):
		var head: bool = joint == joints.size()
		var bone: int = _skeleton.find_bone("head") if head else joints[joint]
		_touched[bone] = true
		var track: int = made.find_track(_path(bone), Animation.TYPE_ROTATION_3D)
		# Lấy mẫu đều để phần cộng thêm chạy mượt cả khi clip chỉ có vài khóa.
		var frames: int = maxi(1, roundi(made.length * FPS))
		var turns: Array[Quaternion] = []
		for frame: int in frames + 1:
			var t: float = made.length * frame / frames
			turns.append(_bend(part, joint, joints.size(), angle.call(t) as float) * made.rotation_track_interpolate(track, t))
		for key: int in range(made.track_get_key_count(track) - 1, -1, -1):
			made.track_remove_key(track, key)
		for frame: int in frames + 1:
			made.rotation_track_insert_key(track, made.length * frame / frames, turns[frame])


## Phần gập thêm của một khớp khi cả phần thân gập [param angle] độ. Đầu xoay ngược lại để vẫn nằm phẳng.
func _bend(part: String, joint: int, count: int, angle: float) -> Quaternion:
	if part == "wings":
		return Quaternion(Vector3.BACK, deg_to_rad(angle) * (1.0 if joint == 0 else -1.0))
	if joint == count:
		return Quaternion(Vector3.RIGHT, deg_to_rad(angle) * 0.85)
	if part == "tail":
		# Có loài cuộn đuôi sang bên hoặc ra trước: nâng theo hướng từ khớp tới chót đuôi.
		var from: Vector3 = _skeleton.get_bone_global_rest(_joints(part)[joint]).origin
		var way: Vector3 = _skeleton.get_bone_global_rest(_skeleton.find_bone("tip")).origin - from
		var side: Vector3 = way.cross(Vector3.UP)
		return Quaternion(side.normalized() if side.length() > 0.02 else Vector3.RIGHT, deg_to_rad(angle) / count * 1.6)
	return Quaternion(Vector3.RIGHT, -deg_to_rad(angle) / count)


## Điểm thấp nhất của [param part] ở giây [param t], khi các khớp [param joints] gập thêm [param angle] độ.
func _low(clip: Animation, t: float, part: String, joints: PackedInt32Array = [], angle: float = 0.0) -> float:
	var poses: Array[Transform3D] = []
	var head: int = _skeleton.find_bone("head")
	for bone: int in _skeleton.get_bone_count():
		var above: int = _skeleton.get_bone_parent(bone)
		var local: Transform3D = _local(clip, bone, t)
		var joint: int = joints.find(bone)
		if joint < 0 and part == "neck" and bone == head and not joints.is_empty():
			joint = joints.size()
		if joint >= 0:
			local.basis = Basis(_bend(part, joint, joints.size(), angle)) * local.basis
		poses.append(poses[above] * local if above >= 0 else local)
	var moves: Array[Transform3D] = []
	for bone: int in _binds:
		moves.append(poses[bone] * _skeleton.get_bone_global_rest(bone).affine_inverse())
	var low: float = INF
	for i: int in _parts[part]:
		var y: float = 0.0
		for k: int in range(i * 4, i * 4 + 4):
			if _weights[k] > 0.0:
				y += (moves[_bones[k]] * _points[i]).y * _weights[k]
		low = minf(low, y)
	return low


## Điểm thấp nhất của cả con trong [param clip], để công cụ in ra và bài kiểm soi.
func lowest(clip: Animation, samples: int = 8) -> float:
	var low: float = INF
	for i: int in samples + 1:
		for part: String in _parts:
			if not _parts[part].is_empty():
				low = minf(low, _low(clip, clip.length * i / samples, part))
	return low


func _path(bone: int) -> NodePath:
	return NodePath("Skeleton:" + _skeleton.get_bone_name(bone))
