class_name PersonModel
extends Node3D
## Người trên đảo, dựng bằng mã cho tới khi có model đã duyệt (AN06): thủ lĩnh hai mẫu và thợ xây.
## Cả người là một lưới bám bảy xương nên mỗi người chỉ tốn một lượt vẽ. Mặt quay về +Z như rồng.

enum Look { LEADER_F, LEADER_M, BUILDER }
enum Bone { HIPS, CHEST, HEAD, ARM_L, ARM_R, LEG_L, LEG_R }

const HEIGHT: float = 1.75
const NAMES: PackedStringArray = ["hips", "chest", "head", "arm_l", "arm_r", "leg_l", "leg_r"]
const PARENTS: PackedInt32Array = [-1, 0, 1, 1, 1, 0, 0]
## Khớp xoay của từng xương, trong không gian của cả người.
const JOINTS: PackedVector3Array = [Vector3(0, 0.46, 0), Vector3(0, 0.5, 0), Vector3(0, 0.84, 0), Vector3(0.2, 0.78, 0), Vector3(-0.2, 0.78, 0), Vector3(0.1, 0.44, 0), Vector3(-0.1, 0.44, 0)]
const SKIN: Color = Color("f3c19c")
const BLUSH: Color = Color("eb9d86")
const HAIR: Color = Color("5a3828")
const EYE: Color = Color("3b2620")
const STRAW: Color = Color("dcb878")
const STRAW_DARK: Color = Color("c49a5c")
const SHOE: Color = Color("8a5a3a")
## Độ dài từng clip, giây; clip lặp thì đầu và cuối trùng dáng.
const LENGTHS: Dictionary[StringName, float] = {&"idle": 3.0, &"walk": 0.8, &"hammer": 1.0, &"wave": 1.5, &"pet": 2.0, &"point": 1.2, &"cheer": 1.5, &"carry": 1.0, &"rest": 3.0}
const LOOPS: Array[StringName] = [&"idle", &"walk", &"hammer", &"carry", &"rest"]
const RATE: float = 16.0
const FAR: float = 130.0

static var _clips: AnimationLibrary
## Lưới đã dựng, theo mẫu và trang phục.
static var _meshes: Dictionary[String, ArrayMesh] = {}
static var _planks: ArrayMesh

## Dáng quay về khi làm xong một cử chỉ.
var rest: StringName = &"idle":
	set(value):
		rest = value
		if is_node_ready() and not is_acting():
			_settle()

var _player: AnimationPlayer = AnimationPlayer.new()
var _load: BoneAttachment3D


## [param outfit] là mã trang phục đang mặc, rỗng khi mặc đồ thường.
func _init(look: Look, outfit: String = "") -> void:
	var skeleton: Skeleton3D = Skeleton3D.new()
	skeleton.name = "Skeleton"
	for i: int in NAMES.size():
		skeleton.add_bone(NAMES[i])
		skeleton.set_bone_parent(i, PARENTS[i])
		skeleton.set_bone_rest(i, Transform3D(Basis.IDENTITY, JOINTS[i] - (JOINTS[PARENTS[i]] if PARENTS[i] >= 0 else Vector3.ZERO)))
	skeleton.reset_bone_poses()
	add_child(skeleton)
	var body: MeshInstance3D = MeshInstance3D.new()
	body.name = "Body"
	var key: String = "%d %s" % [look, outfit]
	if not _meshes.has(key):
		_meshes[key] = _build(look, outfit)
	body.mesh = _meshes[key]
	body.material_override = DecorModel.paint()
	skeleton.add_child(body)
	body.skin = skeleton.create_skin_from_rest_transforms()
	body.skeleton = NodePath("..")
	# Nhìn xa thì người chỉ còn vài điểm ảnh.
	body.visibility_range_end = FAR
	if _clips == null:
		_clips = AnimationLibrary.new()
		for clip: StringName in LENGTHS:
			_clips.add_animation(clip, _animation(clip))
	_player.name = "Clips"
	add_child(_player)
	_player.add_animation_library("", _clips)
	_player.playback_default_blend_time = 0.2


func _ready() -> void:
	_player.animation_finished.connect(func(_clip: StringName) -> void: _settle())
	Settings.changed.connect(_settle)
	_settle()


## Diễn một lần rồi về dáng [member rest], hoặc lặp nếu là clip lặp.
func play(clip: StringName, pace: float = 1.0) -> void:
	if not Settings.reduced_motion:
		_player.play(clip, -1, pace)


## Vác bó gỗ trên vai, hoặc đặt xuống.
func set_loaded(on: bool) -> void:
	if on == (_load != null):
		return
	if not on:
		_load.queue_free()
		_load = null
		return
	if _planks == null:
		var parts: Node3D = Node3D.new()
		for i: int in 3:
			MeshKit.box(parts, [Color("c99b5f"), Color("b98548"), Color("d4aa70")][i], Vector3(0.13, 0.07, 1.25), Vector3((i % 2) * 0.13, 0.07 * (i / 2), 0.05 * i))
		_planks = DecorModel.merge(parts)
		parts.free()
	_load = BoneAttachment3D.new()
	_load.bone_name = "chest"
	var wood: MeshInstance3D = MeshInstance3D.new()
	wood.mesh = _planks
	wood.material_override = DecorModel.paint()
	wood.position = Vector3(-0.36, 0.36, 0.05)
	wood.visibility_range_end = FAR
	_load.add_child(wood)
	get_node("Skeleton").add_child(_load)


func clips() -> AnimationPlayer:
	return _player


func is_acting() -> bool:
	return _player.is_playing() and not LOOPS.has(StringName(_player.current_animation))


func _settle() -> void:
	_player.play(rest)
	if Settings.reduced_motion:
		_player.seek(0.0, true)
		_player.pause()
	else:
		# Hai thợ cạnh nhau không gõ cùng một nhịp.
		_player.seek(randf() * LENGTHS[rest])


# ── Dáng ────────────────────────────────────────────────────────────────────

static func _animation(clip: StringName) -> Animation:
	var made: Animation = Animation.new()
	made.length = LENGTHS[clip]
	made.loop_mode = Animation.LOOP_LINEAR if LOOPS.has(clip) else Animation.LOOP_NONE
	var turns: PackedInt32Array = []
	for title: String in NAMES:
		turns.append(made.add_track(Animation.TYPE_ROTATION_3D))
		made.track_set_path(turns[-1], "Skeleton:" + title)
	var lift: int = made.add_track(Animation.TYPE_POSITION_3D)
	made.track_set_path(lift, "Skeleton:hips")
	var steps: int = ceili(made.length * RATE)
	for step: int in steps + 1:
		var u: float = float(step) / steps
		var pose: PackedVector3Array = pose_at(clip, u)
		for i: int in NAMES.size():
			made.rotation_track_insert_key(turns[i], u * made.length, Quaternion.from_euler(pose[i] * PI / 180.0))
		made.position_track_insert_key(lift, u * made.length, JOINTS[Bone.HIPS] + pose[NAMES.size()])
	return made


## Góc từng xương theo độ, rồi độ nhấc của hông, ở phần [param u] của clip. Tay và chân đưa ra trước là góc x âm.
static func pose_at(clip: StringName, u: float) -> PackedVector3Array:
	var out: PackedVector3Array = []
	out.resize(NAMES.size() + 1)
	var wave: float = sin(TAU * u)
	# Vào và ra êm cho các cử chỉ diễn một lần.
	var ease_in: float = smoothstep(0.0, 0.2, u) * (1.0 - smoothstep(0.8, 1.0, u))
	out[Bone.ARM_L] = Vector3(0, 0, 9)
	out[Bone.ARM_R] = Vector3(0, 0, -9)
	match clip:
		&"idle":
			out[Bone.CHEST] = Vector3(1.5 * wave, 0, 0)
			out[Bone.HEAD] = Vector3(-1.5 * wave, 9 * sin(TAU * u + 0.6) * absf(sin(PI * u)), 0)
			out[Bone.ARM_L].x = 3 * wave
			out[Bone.ARM_R].x = -3 * wave
		&"walk":
			out[Bone.LEG_L] = Vector3(-30 * wave, 0, 0)
			out[Bone.LEG_R] = Vector3(30 * wave, 0, 0)
			out[Bone.ARM_L].x = 26 * wave
			out[Bone.ARM_R].x = -26 * wave
			out[Bone.CHEST] = Vector3(4, 6 * wave, 0)
			out[Bone.HEAD] = Vector3(-3, -5 * wave, 0)
			out[NAMES.size()].y = 0.035 * absf(cos(TAU * u)) - 0.03
		&"hammer":
			# Vung lên chậm, nện xuống nhanh, nảy nhẹ.
			var swing: float = smoothstep(0.0, 0.42, u) if u < 0.42 else 1.0 - smoothstep(0.42, 0.56, u)
			out[Bone.ARM_R] = Vector3(-50 - 95 * swing, 0, -8 - 22 * swing)
			out[Bone.ARM_L] = Vector3(-38 - 10 * swing, 0, 12)
			out[Bone.CHEST] = Vector3(12 - 14 * swing, -6 * swing, 0)
			out[Bone.HEAD] = Vector3(8 + 4 * swing, 0, 0)
			out[Bone.LEG_L] = Vector3(-12, 0, 0)
			out[Bone.LEG_R] = Vector3(12, 0, 0)
			out[NAMES.size()].y = -0.02
		&"carry":
			# Bước ngắn, tay phải giữ bó gỗ trên vai.
			out[Bone.LEG_L] = Vector3(-24 * wave, 0, 0)
			out[Bone.LEG_R] = Vector3(24 * wave, 0, 0)
			out[Bone.ARM_L].x = 18 * wave
			out[Bone.ARM_R] = Vector3(-115, 0, -28)
			out[Bone.CHEST] = Vector3(6, 0, 3 * wave)
			out[NAMES.size()].y = 0.03 * absf(cos(TAU * u)) - 0.03
		&"rest":
			# Ngồi duỗi chân, thở đều.
			out[Bone.LEG_L] = Vector3(-84, -14, 0)
			out[Bone.LEG_R] = Vector3(-84, 14, 0)
			out[Bone.ARM_L] = Vector3(28, 0, 16)
			out[Bone.ARM_R] = Vector3(28, 0, -16)
			out[Bone.CHEST] = Vector3(-10 + 2 * wave, 0, 0)
			out[Bone.HEAD] = Vector3(6, 6 * wave, 0)
			out[NAMES.size()].y = -0.33
		&"wave":
			out[Bone.ARM_R] = Vector3(-8 * ease_in, 0, lerpf(-9, -128 + 18 * sin(TAU * 3 * u), ease_in))
			out[Bone.HEAD] = Vector3(-4, 0, 7) * ease_in
			out[Bone.CHEST] = Vector3(0, 0, 3) * ease_in
		&"pet":
			out[Bone.ARM_R] = Vector3(lerpf(0, -82 + 12 * sin(TAU * 3 * u), ease_in), 14 * ease_in * sin(TAU * 3 * u), -9)
			out[Bone.CHEST] = Vector3(12, 0, 0) * ease_in
			out[Bone.HEAD] = Vector3(-8, 0, 6) * ease_in
		&"point":
			out[Bone.ARM_R] = Vector3(lerpf(0, -95, ease_in), 0, -9)
			out[Bone.HEAD] = Vector3(-5, 0, 0) * ease_in
		&"cheer":
			var hop: float = absf(sin(TAU * u)) * ease_in
			out[Bone.ARM_L] = Vector3(0, 0, lerpf(9, 132 - 14 * hop, ease_in))
			out[Bone.ARM_R] = Vector3(0, 0, lerpf(-9, -132 + 14 * hop, ease_in))
			out[Bone.HEAD] = Vector3(-10, 0, 0) * ease_in
			out[Bone.LEG_L] = Vector3(-14 * hop, 0, 0)
			out[Bone.LEG_R] = Vector3(14 * hop, 0, 0)
			out[NAMES.size()].y = 0.2 * hop
	return out


# ── Hình ────────────────────────────────────────────────────────────────────

## Mỗi xương gom các khối của mình dưới một nút, đúng thứ tự [enum Bone].
static func _build(look: Look, outfit: String) -> ArrayMesh:
	var parts: Node3D = Node3D.new()
	var bones: Array[Node3D] = []
	for i: int in NAMES.size():
		bones.append(Node3D.new())
		parts.add_child(bones[i])
	var shirt: Color = {Look.LEADER_F: Color("f2958a"), Look.LEADER_M: Color("f4ecd6"), Look.BUILDER: Color("e08b3e")}[look]
	if outfit == "outfit.holiday.tet":
		shirt = Color("d8392f")
	var trousers: Color = {Look.LEADER_F: shirt, Look.LEADER_M: Color("5f8f8a"), Look.BUILDER: Color("4f6f8f")}[look]
	var sleeve: Color = SKIN if look == Look.LEADER_F and outfit != "outfit.holiday.tet" else shirt
	# Hông, và chân váy của mẫu nữ.
	MeshKit.ball(bones[Bone.HIPS], trousers, Vector3(0.36, 0.22, 0.28), Vector3(0, 0.47, 0))
	if look == Look.LEADER_F:
		MeshKit.cylinder(bones[Bone.HIPS], shirt, 0.27, 0.16, 0.24, Vector3(0, 0.33, 0))
	MeshKit.cylinder(bones[Bone.CHEST], shirt, 0.19, 0.15, 0.32, Vector3(0, 0.5, 0))
	MeshKit.ball(bones[Bone.CHEST], shirt, Vector3(0.36, 0.2, 0.28), Vector3(0, 0.78, 0))
	for side: int in 2:
		var sign: float = 1.0 if side == 0 else -1.0
		var arm: Node3D = bones[Bone.ARM_L + side]
		MeshKit.ball(arm, sleeve, Vector3(0.14, 0.2, 0.14), Vector3(0.21 * sign, 0.73, 0))
		MeshKit.cylinder(arm, SKIN, 0.045, 0.05, 0.22, Vector3(0.22 * sign, 0.5, 0))
		MeshKit.ball(arm, SKIN, Vector3(0.12, 0.13, 0.12), Vector3(0.22 * sign, 0.48, 0))
		var leg: Node3D = bones[Bone.LEG_L + side]
		MeshKit.cylinder(leg, SKIN if look == Look.LEADER_F else trousers, 0.065, 0.08, 0.36, Vector3(0.1 * sign, 0.1, 0))
		MeshKit.ball(leg, SHOE, Vector3(0.16, 0.14, 0.24), Vector3(0.1 * sign, 0.07, 0.03))
	_head(bones[Bone.HEAD], look, outfit == "outfit.holiday.christmas")
	_wear(bones[Bone.CHEST], outfit)
	match look if outfit.is_empty() or outfit.ends_with("christmas") else -1:
		Look.LEADER_F:
			for i: int in 5:
				var turn: float = (i - 2) * 0.42
				MeshKit.ball(bones[Bone.CHEST], Color("fdf3e0"), Vector3(0.06, 0.07, 0.05), Vector3(sin(turn) * 0.15, 0.8 - 0.05 * cos(turn), cos(turn) * 0.15))
		Look.LEADER_M:
			for spot: Vector3 in [Vector3(0.09, 0.7, 0.155), Vector3(-0.1, 0.6, 0.165), Vector3(-0.07, 0.76, 0.14), Vector3(0.12, 0.56, 0.15)]:
				MeshKit.ball(bones[Bone.CHEST], Color("7fb09a"), Vector3(0.1, 0.05, 0.03), spot, Vector3(0, 0, 40))
		Look.BUILDER:
			MeshKit.box(bones[Bone.CHEST], trousers, Vector3(0.24, 0.2, 0.08), Vector3(0, 0.5, 0.15))
			for x: float in [0.09, -0.09]:
				MeshKit.box(bones[Bone.CHEST], trousers, Vector3(0.05, 0.16, 0.05), Vector3(x, 0.68, 0.14), Vector3(-14, 0, 0))
			# Búa cầm ở tay phải, chĩa ra trước khi tay buông.
			MeshKit.cylinder(bones[Bone.ARM_R], Color("a8743f"), 0.028, 0.028, 0.42, Vector3(-0.22, 0.27, 0.16), Vector3(90, 0, 0))
			MeshKit.box(bones[Bone.ARM_R], Color("7d8790"), Vector3(0.12, 0.26, 0.12), Vector3(-0.22, 0.35, 0.38))
	var made: ArrayMesh = DecorModel.merge(parts, PackedInt32Array(range(NAMES.size())))
	parts.free()
	return made


## Phần trang phục trên thân, cùng kiểu với lớp vẽ trên ảnh thủ lĩnh.
static func _wear(chest: Node3D, outfit: String) -> void:
	match outfit:
		"outfit.holiday.tet":
			MeshKit.cylinder(chest, Color("b8271f"), 0.13, 0.11, 0.07, Vector3(0, 0.83, 0))
			for spot: Vector3 in [Vector3(0.03, 0.76, 0.15), Vector3(0.07, 0.69, 0.155), Vector3(0.1, 0.61, 0.155)]:
				MeshKit.ball(chest, Color("ffd34f"), Vector3.ONE * 0.045, spot)
			for spot: Vector3 in [Vector3(-0.09, 0.7, 0.15), Vector3(-0.05, 0.57, 0.165)]:
				for i: int in 5:
					MeshKit.ball(chest, Color("ffd34f"), Vector3(0.045, 0.045, 0.03), spot + Vector3(cos(TAU * i / 5), sin(TAU * i / 5), 0) * 0.035)
		"outfit.holiday.halloween":
			MeshKit.cylinder(chest, Color("4d3b80"), 0.33, 0.16, 0.56, Vector3(0, 0.27, -0.09))
			MeshKit.cylinder(chest, Color("7a63b5"), 0.17, 0.24, 0.1, Vector3(0, 0.8, -0.03))
			MeshKit.ball(chest, Color("f0a13a"), Vector3(0.12, 0.1, 0.08), Vector3(0, 0.78, 0.18))
		"outfit.season.1", "outfit.season.12":
			var wool: Color = Color("dd5a48") if outfit == "outfit.season.1" else Color("4c78b8")
			var stripe: Color = Color("ffe9a8") if outfit == "outfit.season.1" else Color("d6f1fb")
			MeshKit.cylinder(chest, wool, 0.23, 0.21, 0.11, Vector3(0, 0.78, 0.02))
			MeshKit.box(chest, wool, Vector3(0.11, 0.3, 0.05), Vector3(0.09, 0.5, 0.18), Vector3(-6, 0, 0))
			for y: float in [0.53, 0.6]:
				MeshKit.box(chest, stripe, Vector3(0.115, 0.03, 0.055), Vector3(0.09, y, 0.182), Vector3(-6, 0, 0))


static func _head(head: Node3D, look: Look, santa: bool) -> void:
	var middle: Vector3 = Vector3(0, 1.12, 0)
	MeshKit.ball(head, SKIN, Vector3(0.62, 0.56, 0.56), middle)
	for sign: float in [1.0, -1.0]:
		MeshKit.ball(head, SKIN, Vector3(0.12, 0.15, 0.09), middle + Vector3(0.31 * sign, -0.02, 0))
		MeshKit.ball(head, EYE, Vector3(0.075, 0.1, 0.05), middle + Vector3(0.12 * sign, 0.0, 0.262))
		MeshKit.ball(head, Color.WHITE, Vector3(0.026, 0.03, 0.02), middle + Vector3(0.12 * sign + 0.015, 0.025, 0.286))
		MeshKit.ball(head, BLUSH, Vector3(0.11, 0.06, 0.04), middle + Vector3(0.19 * sign, -0.09, 0.215), Vector3(0, 35 * sign, 0))
	MeshKit.ball(head, BLUSH, Vector3(0.06, 0.05, 0.05), middle + Vector3(0, -0.05, 0.28))
	# Miệng cười: giữa thấp, hai mép cong lên.
	for i: int in 3:
		var side: float = i - 1.0
		MeshKit.ball(head, Color("a8433c"), Vector3(0.085, 0.034, 0.03), middle + Vector3(side * 0.045, -0.142 + 0.014 * absf(side), 0.246), Vector3(0, 0, 32 * side))
	# Tóc: sau gáy và mái; mẫu nữ có hai lọn buông.
	MeshKit.ball(head, HAIR, Vector3(0.66, 0.56, 0.52), middle + Vector3(0, 0.05, -0.08))
	MeshKit.ball(head, HAIR, Vector3(0.52, 0.16, 0.2), middle + Vector3(0, 0.2, 0.18), Vector3(-20, 0, 0))
	if look == Look.LEADER_F:
		for sign: float in [1.0, -1.0]:
			MeshKit.ball(head, HAIR, Vector3(0.2, 0.42, 0.28), middle + Vector3(0.29 * sign, -0.14, -0.05), Vector3(0, 0, 8 * sign))
	var top: Vector3 = middle + Vector3(0, 0.2, -0.02)
	if look == Look.BUILDER:
		MeshKit.ball(head, Color("f2c14b"), Vector3(0.68, 0.5, 0.64), top + Vector3(0, 0.04, 0))
		MeshKit.cylinder(head, Color("f2c14b"), 0.4, 0.37, 0.045, top + Vector3(0, -0.01, 0.05))
		MeshKit.ball(head, Color("d99f33"), Vector3(0.1, 0.56, 0.6), top + Vector3(0, 0.045, 0))
		return
	if santa:
		MeshKit.cylinder(head, Color("f7f3ea"), 0.35, 0.34, 0.12, top + Vector3(0, -0.03, 0))
		MeshKit.cylinder(head, Color("d43f35"), 0.32, 0.17, 0.26, top + Vector3(0, 0.08, 0))
		MeshKit.ball(head, Color("d43f35"), Vector3(0.36, 0.24, 0.34), top + Vector3(0.05, 0.34, 0))
		MeshKit.cylinder(head, Color("d43f35"), 0.13, 0.04, 0.3, top + Vector3(0.22, 0.2, 0), Vector3(0, 0, -115))
		MeshKit.ball(head, Color("f7f3ea"), Vector3.ONE * 0.15, top + Vector3(0.37, 0.24, 0))
		return
	MeshKit.cylinder(head, STRAW, 0.48, 0.45, 0.05, top)
	MeshKit.ball(head, STRAW, Vector3(0.62, 0.52, 0.6), top + Vector3(0, 0.07, 0))
	MeshKit.cylinder(head, Color("4d9c97") if look == Look.LEADER_M else STRAW_DARK, 0.325, 0.31, 0.08, top + Vector3(0, 0.05, 0))
	if look == Look.LEADER_F:
		var flower: Vector3 = top + Vector3(0.27, 0.12, 0.2)
		for i: int in 5:
			var turn: float = TAU * i / 5
			MeshKit.ball(head, Color("ee6f93"), Vector3(0.12, 0.12, 0.06), flower + Vector3(cos(turn) * 0.07, sin(turn) * 0.07, 0), Vector3(0, 45, 0))
		MeshKit.ball(head, Color("f6cf5a"), Vector3(0.06, 0.06, 0.08), flower + Vector3(0.03, 0, 0.03))
