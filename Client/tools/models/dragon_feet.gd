extends RefCounted
## Đặt bàn chân của từng loài xuống đất. Clip dùng chung của họ chỉ xoay khớp theo một khung mẫu, còn chân mỗi loài dài ngắn
## khác nhau: ở đây tính lại đùi và cẳng chân theo đúng khớp và đúng đế chân của loài, rồi ghi ra một thư viện riêng.
## Đi thì chân trụ lùi đều đúng bằng tốc độ thân, không trượt; đứng thì chân ghim tại chỗ dù thân nhún, lắc.

const Clips := preload("dragon_clips.gd")
const Import := preload("dragon_import.gd")
const Specs := preload("dragon_specs.gd")
const Slither := preload("dragon_slither.gd")
const FPS: float = 30.0

const WALKS: PackedStringArray = ["walk", "walk_young", "walk_tired"]
const LYING: PackedStringArray = ["sleep", "sleep_left", "sleep_right", "defeat", "idle_lazy"]
## Chân không chạm đất, để nguyên.
const AIRBORNE: PackedStringArray = ["dangle", "swim"]
## Clip có nhấc chân thì chân rời đất theo đúng phần nhấc đó; còn lại ghim hẳn.
const PLANTED: PackedStringArray = [
	"idle", "guard", "idle_sit", "idle_restless", "eat", "work", "happy", "attack", "breathe", "hit", "play_pounce", "play_dodge", "shy_turn", "greet_bow",
	"parent_greet", "nose_touch", "yawn", "look_sky", "stretch", "beg_food", "evolve_pose", "alert", "hungry_sniff", "shake_dry", "reveal_roar",
]
## Phần của vòng bước mà một chân đứng trên đất, sải bước so với chiều cao khớp hông, và độ nhấc chân, theo họ.
const DUTY: float = 0.62
const STRIDE: PackedFloat32Array = [0.76, 0.74, 0.64, 0.0, 0.78, 0.58]
const LIFT: PackedFloat32Array = [0.10, 0.09, 0.075, 0.0, 0.13, 0.06]
## Độ: gót nhổ lên cuối nhịp trụ, mũi chân hếch lúc sắp chạm.
const PUSH_OFF: PackedFloat32Array = [24.0, 22.0, 16.0, 0.0, 34.0, 12.0]
const LAND: PackedFloat32Array = [9.0, 9.0, 6.0, 0.0, 14.0, 4.0]
## Model được nặn với chân duỗi thẳng. Thân hạ chừng này (so với chiều cao khớp hông) cho gối và khuỷu hơi chùng như thú thật.
const CROUCH: PackedFloat32Array = [0.08, 0.08, 0.07, 0.0, 0.06, 0.09]
## Gối sau và gối chim gập ra trước, khuỷu chân trước gập ra sau; cả hai hơi xoè ra ngoài.
const SPLAY: float = 0.22
## Nửa bề dày của chân ở khớp gối.
const KNEE_THICK: float = 0.085
const SOFT: float = 0.07
## Chỗ bàn chân khi nằm so với khi đứng (ra ngoài, lên trước), theo chiều cao khớp hông: chân trước rồi chân sau.
const CURLED: PackedVector2Array = [Vector2(0.10, 0.62), Vector2(0.26, 0.42)]
## Chim nằm thì gấp gối, cả xương bàn chân áp xuống đất ngay dưới bụng.
const SQUATTED: Vector2 = Vector2(0.02, 0.16)
## Lưng dốc lên lúc ngồi: hông quay cả góc, các khớp phía trên gập trả lại từng phần.
const SEATED: Dictionary[String, float] = {"pelvis": 1.0, "waist": -0.12, "chest": -0.12, "neck_01": -0.22, "neck_02": -0.22, "head": -0.32}
const SPRAWLED: PackedVector2Array = [Vector2(0.14, 0.34), Vector2(0.14, -0.30)]

## Lúc khép cánh, cẳng và chót cánh gập về mép sau chừng này độ.
const FLEX_ELBOW: float = 24.0
const FLEX_TIP: float = 30.0

class Leg:
	var title: String
	var upper: int
	var lower: int
	var foot: int
	## Gốc ngón, chỉ chim có; không có thì -1.
	var toes: int
	var front: bool
	var left: bool
	## Đế chân: các đỉnh sát đất, tính từ khớp cuối (cổ chân, hoặc gốc ngón của chim).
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
## Xương giữ từng đỉnh chặt nhất.
var _owners: PackedInt32Array = []
## Chỉ có với họ rắn.
var _slither: Slither


## [param scene] là cảnh DRG_xxx.scn. Họ rắn không có chân nên chỉ đặt lại các dáng nằm.
func bake(scene: Node, family: int, shared: AnimationLibrary) -> AnimationLibrary:
	open(scene, family)
	var made: AnimationLibrary = AnimationLibrary.new()
	for clip: String in shared.get_animation_list():
		var source: Animation = shared.get_animation(clip)
		# Clip do họa sĩ đưa vào GLB đã có tư thế riêng.
		if source.has_meta("from_glb") or AIRBORNE.has(clip) and _slither == null:
			continue
		if _slither != null and _slither.has(clip):
			var drawn: Animation = _slither.make(clip, source)
			if not clip in ["dangle", "fly"]:
				_keep_above(drawn)
			made.add_animation(clip, drawn)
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
	if _legs.is_empty():
		_slither = Slither.new()
		_slither.open(_skeleton, _points, _owners)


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
		leg.foot = _skeleton.find_bone(tag + "_foot")
		leg.toes = _skeleton.find_bone(tag + "_toes")
		leg.front = tag.contains("_f")
		leg.left = tag.ends_with("l")
		var end: Vector3 = _skeleton.get_bone_global_rest(_end(leg)).origin
		for i: int in _points.size():
			if _points[i].y > 0.1:
				continue
			for k: int in 4:
				if _binds[_bones[i * 4 + k]] in [leg.foot, leg.toes] and _weights[i * 4 + k] > 0.5:
					leg.sole.append(_points[i] - end)
		if leg.sole.is_empty():
			leg.sole.append(Vector3(0, -end.y, 0))
		_legs.append(leg)


func _end(leg: Leg) -> int:
	return leg.toes if leg.toes >= 0 else leg.foot


func _plant(clip: String, source: Animation) -> Animation:
	var made: Animation = source.duplicate(true)
	var frames: int = maxi(1, roundi(source.length * FPS))
	var hips: int = made.find_track(_path(_base), Animation.TYPE_POSITION_3D)
	_touched.clear()
	_fold_wings(clip, made)
	if LYING.has(clip):
		_lay_down(clip, made, hips)
	elif clip == "eat":
		_reach_food(made)
	elif clip == "idle_sit":
		if _family == Specs.Rig.FEATHERED or _legs.is_empty():
			_lay_down(clip, made, hips)
		else:
			_sit(made, hips)
	_keep_above(made)
	var stride: float = 0.0
	if WALKS.has(clip) and not _legs.is_empty():
		stride = STRIDE[_family] * _skeleton.get_bone_global_rest(_legs[-1].upper).origin.y
		# Tốc độ đi trên đất của clip này ở cỡ gốc; DragonModel dùng để chỉnh nhịp bước.
		made.set_meta("ground_speed", stride / (DUTY * source.length))
	var stands: bool = WALKS.has(clip) or PLANTED.has(clip)
	if stands and clip != "idle_sit" and not _legs.is_empty():
		_sink(made, hips, CROUCH[_family] * _skeleton.get_bone_global_rest(_legs[-1].upper).origin.y)
	for leg: Leg in _legs if stands or LYING.has(clip) else [] as Array[Leg]:
		var bones: PackedInt32Array = [leg.upper, leg.lower, leg.foot]
		if leg.toes >= 0:
			bones.append(leg.toes)
		var turns: PackedInt32Array = []
		for bone: int in bones:
			_touched[bone] = true
			made.remove_track(made.find_track(_path(bone), Animation.TYPE_ROTATION_3D))
		for bone: int in bones:
			turns.append(made.add_track(Animation.TYPE_ROTATION_3D))
			made.track_set_path(turns[-1], _path(bone))
		for frame: int in frames + 1:
			var t: float = source.length * frame / frames
			var parent: Transform3D = _parent(made, leg, t)
			var sunk: float = 0.0
			if LYING.has(clip) or clip == "idle_sit" and leg.toes >= 0:
				sunk = clampf((_skeleton.get_bone_global_rest(_base).origin.y - made.position_track_interpolate(made.find_track(_path(_base), Animation.TYPE_POSITION_3D), t).y) / _drop, 0.0, 1.0)
			var pose: Array[Quaternion] = _solve(clip, source, leg, t, parent, stride, sunk)
			for i: int in bones.size():
				made.rotation_track_insert_key(turns[i], t, pose[i])
	made.optimize(0.002, 0.012, 3)
	return made


## Khép cánh: xoay cả cánh ở vai cho sải cánh chỉ ra sau, phần lông hoặc màng rủ xuống ôm hai bên sườn.
## Mỗi loài dựng cánh một hướng nên góc lấy từ chính lưới của loài đó.
func _fold_wings(clip: String, made: Animation) -> void:
	var frames: int = maxi(1, roundi(made.length * FPS))
	for title: String in ["wing_l_upper", "wing_r_upper"]:
		var wing: int = _skeleton.find_bone(title)
		if wing >= 0 and not _shut.has(wing):
			_shut[wing] = _shut_wing(wing, 1.0 if title == "wing_l_upper" else -1.0)
	# Loài có một cánh chưa gắn xương thì để cả hai cánh như cũ cho cân.
	_closed = Clips.folded(clip, 0.0) > 0.5 and not _shut.is_empty() and not _shut.values().has(Quaternion.IDENTITY)
	for side: float in [1.0, -1.0]:
		var bone: int = _skeleton.find_bone("wing_l_upper" if side > 0.0 else "wing_r_upper")
		if bone < 0 or Clips.folded(clip, 0.0) <= 0.0 or _shut.values().has(Quaternion.IDENTITY):
			continue
		for joint: int in [bone] + _flex.keys():
			if not _in_wing(joint, bone):
				continue
			_touched[joint] = true
			var folded: Quaternion = _shut[bone] if joint == bone else _flex[joint]
			var track: int = made.find_track(_path(joint), Animation.TYPE_ROTATION_3D)
			var turns: Array[Quaternion] = []
			for frame: int in frames + 1:
				var t: float = made.length * frame / frames
				turns.append(made.rotation_track_interpolate(track, t) * Quaternion.IDENTITY.slerp(folded, Clips.folded(clip, t)))
			for key: int in range(made.track_get_key_count(track) - 1, -1, -1):
				made.track_remove_key(track, key)
			for frame: int in frames + 1:
				made.rotation_track_insert_key(track, made.length * frame / frames, turns[frame])


## Xương [param bone] nằm trong cánh có gốc là [param wing].
func _in_wing(bone: int, wing: int) -> bool:
	while bone >= 0:
		if bone == wing:
			return true
		bone = _skeleton.get_bone_parent(bone)
	return false


func _shut_wing(bone: int, side: float) -> Quaternion:
	var root: Vector3 = _skeleton.get_bone_global_rest(bone).origin
	var mine: PackedVector3Array = []
	var far: float = 0.0
	for i: int in _points.size():
		if _in_wing(_owners[i], bone):
			mine.append(_points[i] - root)
			far = maxf(far, mine[-1].length())
	if mine.is_empty():
		return Quaternion.IDENTITY
	var span: Vector3 = Vector3.ZERO
	for point: Vector3 in mine:
		if point.length() > far * 0.85:
			span += point
	span = span.normalized()
	var trail: Vector3 = Vector3.ZERO
	for point: Vector3 in mine:
		trail += point - span * point.dot(span)
	# Cẳng và chót cánh gập thêm về phía mép sau, như quạt xếp, để cánh khép không còn là một tấm phẳng.
	var hinge: Vector3 = span.cross(trail).normalized()
	for title: String in ["fore", "lower", "tip"]:
		var joint: int = _skeleton.find_bone("wing_%s_%s" % ["l" if side > 0.0 else "r", title])
		if joint >= 0:
			_flex[joint] = Quaternion(hinge, deg_to_rad(FLEX_TIP if title == "tip" else FLEX_ELBOW))
	return _aim(span, trail, Vector3(side * 0.24, 0.06, -1.0), Vector3(side * 0.5, -1.0, 0.0))


func _sink(made: Animation, hips: int, deep: float) -> void:
	_touched[_base] = true
	for key: int in made.track_get_key_count(hips):
		made.track_set_key_value(hips, key, (made.track_get_key_value(hips, key) as Vector3) - Vector3(0, deep, 0))


## Góc xoay của đùi, cẳng, cổ chân (và ngón của chim), mỗi góc trong hệ của khớp trên.
func _solve(clip: String, source: Animation, leg: Leg, t: float, parent: Transform3D, stride: float, sunk: float) -> Array[Quaternion]:
	var end: int = _end(leg)
	var home: Vector3 = _skeleton.get_bone_global_rest(end).origin
	var turned: Quaternion = parent.basis.get_rotation_quaternion()
	var hip: Vector3 = parent * _skeleton.get_bone_rest(leg.upper).origin
	var foot: Quaternion = Quaternion.IDENTITY
	var goal: Vector3 = home
	# Chim: độ ngả của xương bàn chân (từ gốc ngón lên cổ chân) thêm vào ngoài đường hông tới ngón.
	var cocked: float = 0.0
	if WALKS.has(clip):
		# Pha như trong dragon_clips.gd: chân chạm đất ở pha 0,25.
		var phase: float = fposmod(t / source.length + (0.0 if leg.left else 0.5) + (0.25 if leg.front else 0.0) - 0.25, 1.0)
		var pitch: float
		var lift: float = 0.0
		if phase < DUTY:
			var u: float = phase / DUTY
			goal.z += stride * (0.5 - u)
			pitch = LAND[_family] * (1.0 - smoothstep(0.0, 0.14, u)) - PUSH_OFF[_family] * smoothstep(0.72, 1.0, u)
		else:
			var v: float = (phase - DUTY) / (1.0 - DUTY)
			goal.z += stride * (-0.5 + smoothstep(-0.12, 0.92, v) * 1.03 - 0.03 * smoothstep(0.9, 1.0, v) - smoothstep(-0.12, 0.92, 0.0) * 1.03 * (1.0 - v))
			lift = LIFT[_family] * sin(PI * pow(v, 0.8)) * (0.6 if clip == "walk_tired" else 1.25 if clip == "walk_young" else 1.0)
			# Vừa rời đất thì bàn chân gập rủ xuống, gần chạm mới hếch lên.
			pitch = lerpf(-PUSH_OFF[_family] * (1.0 + sin(PI * minf(v * 1.6, 1.0)) * 0.9), LAND[_family], smoothstep(0.2, 0.95, v))
			cocked = 26.0 * sin(PI * v)
		foot = Quaternion(Vector3.RIGHT, -deg_to_rad(pitch))
		# Gót nhổ lên thì xoay quanh mũi chân, gót chạm xuống thì xoay quanh gót, nên chỗ chạm đất không trượt.
		var pivot: Vector3 = _pivot(leg, pitch < 0.0)
		goal.z += pivot.z - (foot * pivot).z
		goal.y = _ground(leg, foot) + lift
	elif clip == "idle_sit" and leg.toes < 0:
		# Ngồi như chó: chân trước chống thẳng dưới vai, bàn chân sau đặt lên trước hông, gối chĩa ra ngoài.
		var tall: float = _skeleton.get_bone_global_rest(leg.upper).origin.y
		goal = Vector3(home.x * (1.0 if leg.front else 1.25), home.y, home.z - _drawn if leg.front else home.z + 0.2 * tall)
	elif LYING.has(clip) or clip == "idle_sit":
		# Nằm ngủ thì co chân dưới bụng, gục thì xoài ra; bàn chân luôn úp xuống đất.
		var tall: float = _skeleton.get_bone_global_rest(leg.upper).origin.y
		var shift: Vector2 = (SQUATTED if leg.toes >= 0 else (SPRAWLED if clip == "defeat" else CURLED)[0 if leg.front else 1]) * tall * sunk
		# Lưng cuộn sang bên thì chân trước theo ngực.
		var under: Vector3 = parent * (_skeleton.get_bone_global_rest(_skeleton.get_bone_parent(leg.upper)).affine_inverse() * home)
		var flat: Quaternion = Quaternion(Vector3.UP, atan2((turned * Vector3.BACK).x, (turned * Vector3.BACK).z))
		foot = Quaternion.IDENTITY.slerp(flat, sunk)
		goal = home.lerp(Vector3(under.x, home.y, under.z), sunk) + foot * Vector3(shift.x * (1.0 if leg.left else -1.0), 0, shift.y)
		goal.y = _ground(leg, foot)
		cocked = 71.0 * sunk
	elif clip == "guard":
		# Thế thủ: chân dạng rộng cho vững, chân trước nhích lên.
		goal = Vector3(home.x * 1.14, home.y, home.z + (0.05 if leg.front else -0.05))
	else:
		# Phần nhấc chân đọc từ góc gập trong clip chung; thân nảy lên thì chân rời đất theo.
		var thigh: Quaternion = _turn_at(source, leg.upper, t)
		var shin: Quaternion = _turn_at(source, leg.lower, t)
		var bent: float = maxf(rad_to_deg(thigh.get_angle()) - 6.0, 0.0) + 0.5 * rad_to_deg(shin.get_angle())
		var raised: float = smoothstep(7.0, 32.0, bent) if clip in ["happy", "work", "attack", "idle_restless", "play_pounce", "play_dodge", "beg_food", "shy_turn"] else 0.0
		var above: float = _parent_rest(leg).y - CROUCH[_family] * _skeleton.get_bone_global_rest(leg.upper).origin.y
		var rise: float = maxf(0.0, parent.origin.y - above) if clip in ["happy", "play_pounce", "play_dodge"] else 0.0
		var free: Transform3D = parent * Transform3D(Basis(thigh), _skeleton.get_bone_rest(leg.upper).origin) * Transform3D(Basis(shin), _skeleton.get_bone_rest(leg.lower).origin)
		var loose: Vector3 = free * (home - _skeleton.get_bone_global_rest(leg.lower).origin)
		foot = Quaternion.IDENTITY.slerp(free.basis.get_rotation_quaternion(), raised * 0.6)
		goal = home.lerp(Vector3(loose.x, home.y, loose.z), raised)
		goal.y = _ground(leg, foot) + rise + raised * 0.07
		cocked = 20.0 * raised
	var out: Array[Quaternion] = []
	if leg.toes >= 0:
		# Xương bàn chân chim ngả theo nửa góc của cả chân, nên gối và cổ chân cùng gập như chim thật.
		var line: Vector3 = hip - goal
		var lean: float = atan2(line.z, line.y) * 0.75 * (1.0 - sunk) - deg_to_rad(cocked)
		var shank: Quaternion = Quaternion(Vector3.RIGHT, lean)
		var ankle: Vector3 = goal + shank * (_skeleton.get_bone_global_rest(leg.foot).origin - home)
		out = _bend_knee(leg, parent, hip, ankle, shank)
		out.append(shank.inverse() * foot)
		return out
	return _bend_knee(leg, parent, hip, goal, foot)


## Hai đoạn đùi và cẳng nối từ hông [param hip] tới cổ chân [param ankle], gối gập về phía giải phẫu của nó.
func _bend_knee(leg: Leg, parent: Transform3D, hip: Vector3, ankle: Vector3, foot: Quaternion) -> Array[Quaternion]:
	var thigh_rest: Vector3 = _skeleton.get_bone_rest(leg.lower).origin
	var shin_rest: Vector3 = _skeleton.get_bone_rest(leg.foot).origin
	var a: float = thigh_rest.length()
	var b: float = shin_rest.length()
	var way: Vector3 = ankle - hip
	var far: float = clampf(way.length(), absf(a - b) + 0.01, (a + b) * 0.9995)
	way = way.normalized()
	var side: float = SPLAY if leg.left else -SPLAY
	var pole: Vector3 = Vector3(side, 0, -1.0 if leg.front else 1.0)
	var turned: Quaternion = parent.basis.get_rotation_quaternion()
	var hinge: Vector3 = way.cross(turned * pole).normalized()
	var open: float = acos(clampf((a * a + far * far - b * b) / (2.0 * a * far), -1.0, 1.0))
	var thigh_way: Vector3 = way.rotated(hinge, open)
	var knee: Vector3 = hip + thigh_way * a
	# Thân hạ thấp thì khuỷu, gối ngả ra ngoài và tì lên đất chứ không xuyên xuống.
	# Ngả tối đa 84 độ: quá nữa thì gối vòng ra phía ngược lại.
	for i: int in 7:
		if knee.y >= KNEE_THICK:
			break
		hinge = hinge.rotated(way, deg_to_rad(12.0 if leg.left == leg.front else -12.0))
		thigh_way = way.rotated(hinge, open)
		knee = hip + thigh_way * a
	var shin_way: Vector3 = (hip + way * far - knee).normalized()
	var rest_hinge: Vector3 = thigh_rest.normalized().cross(pole).normalized()
	var thigh: Quaternion = _aim(thigh_rest, rest_hinge, thigh_way, hinge)
	var shin: Quaternion = _aim(shin_rest, rest_hinge, shin_way, hinge)
	return [turned.inverse() * thigh, thigh.inverse() * shin, shin.inverse() * foot]


## Góc xoay đưa [param from] về hướng [param to] mà bản lề của khớp vẫn trùng nhau, nên chân không bị vặn.
static func _aim(from: Vector3, from_hinge: Vector3, to: Vector3, to_hinge: Vector3) -> Quaternion:
	return (_frame(to, to_hinge) * _frame(from, from_hinge).transposed()).get_rotation_quaternion()


static func _frame(way: Vector3, hinge: Vector3) -> Basis:
	var y: Vector3 = way.normalized()
	var x: Vector3 = (hinge - y * hinge.dot(y)).normalized()
	return Basis(x, y, x.cross(y))


func _turn_at(clip: Animation, bone: int, t: float) -> Quaternion:
	return clip.rotation_track_interpolate(clip.find_track(_path(bone), Animation.TYPE_ROTATION_3D), t)


## Mũi chân hoặc gót chân của đế.
func _pivot(leg: Leg, toe: bool) -> Vector3:
	var best: Vector3 = leg.sole[0]
	for point: Vector3 in leg.sole:
		if point.y < 0.05 - _skeleton.get_bone_global_rest(_end(leg)).origin.y and (point.z > best.z) == toe:
			best = point
	return best


## Độ cao của khớp cuối để đế chân xoay [param foot] vừa chạm đất.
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
		_owners.append(_binds[_bones[best]])
		var part: String = owners[_owners[i]]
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
		if title.begins_with("neck_") or title in ["spine_01", "spine_02", "spine_03"]:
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
	_settle(made, end, "neck", share, not clip.begins_with("idle"))
	_settle(made, end, "tail", share, true)
	_settle(made, end, "wings", share, false)

## Góc khép của mỗi cánh.
var _closed: bool = false
## Độ gập thêm của cẳng và chót cánh lúc khép, theo xương.
var _flex: Dictionary[int, Quaternion] = {}
var _shut: Dictionary[int, Quaternion] = {}
## Vai lùi lại chừng này mét khi ngồi, chân trước theo vai.
var _drawn: float = 0.0


## Ngồi: hông hạ gần sát đất, lưng dốc lên để vai còn nguyên độ cao, cổ và đầu gập lại cho mắt nhìn ngang.
func _sit(made: Animation, hips: int) -> void:
	var middle: Vector3 = _skeleton.get_bone_global_rest(_base).origin
	var hip: Vector3
	var shoulder: Vector3
	for leg: Leg in _legs:
		if leg.front:
			shoulder = _skeleton.get_bone_global_rest(leg.upper).origin - middle
		else:
			hip = _skeleton.get_bone_global_rest(leg.upper).origin - middle
	var angle: float = 0.0
	var drop: float = 0.0
	while angle < 36.0:
		var turn: Quaternion = Quaternion(Vector3.RIGHT, -deg_to_rad(angle))
		drop = (turn * shoulder - shoulder).y + 0.03 * (shoulder.y + middle.y)
		if drop - (turn * hip - hip).y >= 0.5 * (hip.y + middle.y):
			break
		angle += 1.0
	_drawn = shoulder.z - (Quaternion(Vector3.RIGHT, -deg_to_rad(angle)) * shoulder).z
	_sink(made, hips, drop)
	for title: String in SEATED:
		var bone: int = _skeleton.find_bone(title)
		var track: int = made.find_track(_path(bone), Animation.TYPE_ROTATION_3D)
		_touched[bone] = true
		for key: int in made.track_get_key_count(track):
			made.track_set_key_value(track, key, Quaternion(Vector3.RIGHT, -deg_to_rad(angle * SEATED[title])) * (made.track_get_key_value(track, key) as Quaternion))
	# Đuôi duỗi dọc mặt đất.
	_settle(made, 0.0, "tail", func(_t: float) -> float: return 1.0, true)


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
		"neck": ["neck_01", "neck_02", "spine_03", "spine_02", "spine_01"], "tail": ["tail_01", "tail_02", "tail_03", "tail_04", "tail_05", "tail_06", "spine_09", "spine_10", "spine_11", "spine_12"],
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
		if not touch and angle < 0.0 or part == "wings" and _closed and angle > 16.0:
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
			while least < -0.008 and angle < ((50.0 if _family == Specs.Rig.FEATHERED else 36.0) if part == "tail" else 16.0 if part == "wings" and _closed else 60.0):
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
	if part == "wings" and _closed:
		# Cánh khép chỉ ra sau: nhấc chót cánh lên.
		return Quaternion(Vector3.RIGHT, deg_to_rad(angle) * (0.7 if joint < 2 else 0.0))
	if part == "wings":
		return Quaternion(Vector3.BACK, deg_to_rad(angle) * (1.0 if joint == 0 else -1.0))
	if joint == count:
		return Quaternion(Vector3.RIGHT, deg_to_rad(angle) * 0.85)
	if part == "tail":
		# Đuôi chim là lông cứng nên nhấc cả đuôi từ gốc, không bẻ cong ở giữa.
		# Có loài cuộn đuôi sang bên hoặc ra trước: nâng theo hướng từ khớp tới chót đuôi.
		var from: Vector3 = _skeleton.get_bone_global_rest(_joints(part)[joint]).origin
		var way: Vector3 = _skeleton.get_bone_global_rest(_skeleton.find_bone("tip")).origin - from
		var side: Vector3 = way.cross(Vector3.UP)
		return Quaternion(side.normalized() if side.length() > 0.02 else Vector3.RIGHT, deg_to_rad(angle) * (([0.8, 0.5, 0.2, 0.1][joint] if _family == Specs.Rig.FEATHERED else 1.6 / count) as float))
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
