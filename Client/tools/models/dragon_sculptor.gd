extends RefCounted
## Nặn một loài rồng ở tuổi trưởng thành: thân liền khối, mặt, sừng, cánh, đuôi, kèm danh sách xương.
## Mặt nhìn về +Z, bàn chân ở y = 0. Tên xương theo rig trong animation_specs.json, lược bớt khớp nhỏ.

const Builder := preload("model_builder.gd")
const Sculpt := preload("sdf_sculpt.gd")
const Specs := preload("dragon_specs.gd")

## Cỡ ô lưới da theo họ (thứ tự Specs.Rig), chọn để cả con dưới 4.500 tam giác.
const CELLS: PackedFloat32Array = [0.081, 0.084, 0.098, 0.077, 0.077, 0.079]
const WHITE: Color = Color("fffdf6")
const PUPIL: Color = Color("2a1c16")
const MOUTH: Color = Color("8e3038")
const TONGUE: Color = Color("ee8088")
const CLAW: Color = Color("f6ead0")
const BLUSH: Color = Color(0.98, 0.48, 0.45, 0.42)
const HEAD_TILT: float = -20.0

var builder: Builder = Builder.new()
var bone_names: PackedStringArray = []
var bone_parents: PackedInt32Array = []
## Vị trí khớp trong không gian model; khớp nghỉ không xoay.
var bone_places: PackedVector3Array = []

var _skin: Sculpt = Sculpt.new()
var _spec: Specs.Spec
var _head: Transform3D
## Sống lưng từ gáy tới chót đuôi, kèm bán kính và xương, để gắn gai.
var _spine: Array[Vector3] = []
var _spine_radius: PackedFloat32Array = []
var _spine_bones: PackedInt32Array = []


func sculpt(id: String) -> void:
	_spec = Specs.of(id)
	match _spec.rig:
		Specs.Rig.SERPENT: _serpent_body()
		Specs.Rig.FEATHERED: _bird_body()
		_: _four_legged_body()
	_head_skin()
	_skin_marks()
	_skin.mesh_into(builder, CELLS[_spec.rig])
	_guide()
	_face()
	_horns()
	_ears()
	_back()
	_tail()
	match _spec.rig:
		Specs.Rig.WINGED: _bat_wings()
		Specs.Rig.FEATHERED: _bird_wings()
	_marks()
	builder.shade_corners(0.45, 0.75)


## Ghi cho mỗi đỉnh da nó nằm đâu dọc sống lưng, để hoa văn theo gen chạy đúng dọc thân kể cả khi thân uốn cong.
func _guide() -> void:
	var lengths: PackedFloat32Array = [0.0]
	for i: int in range(1, _spine.size()):
		lengths.append(lengths[-1] + _spine[i].distance_to(_spine[i - 1]))
	var skull: int = bone("head")
	for i: int in builder.points.size():
		if builder.zones[i] < 0.5:
			continue
		var best: float = INF
		var along: float = 0.0
		for k: int in _spine.size() - 1:
			var step: Vector3 = _spine[k + 1] - _spine[k]
			var t: float = clampf((builder.points[i] - _spine[k]).dot(step) / step.length_squared(), 0, 1)
			var gap: float = builder.points[i].distance_squared_to(_spine[k] + step * t)
			if gap < best:
				best = gap
				along = lerpf(lengths[k], lengths[k + 1], t) / lengths[-1]
		for j: int in 4:
			if builder.bones[i * 4 + j] == skull:
				along -= builder.weights[i * 4 + j]
		builder.guides[i] = Vector2(along, acos(clampf(builder.normals[i].y, -1, 1)) / PI)


# ── Xương và thân ───────────────────────────────────────────────────────────

func _bone(title: String, parent: String, place: Vector3) -> int:
	bone_names.append(title)
	bone_parents.append(bone_names.find(parent) if not parent.is_empty() else -1)
	bone_places.append(place)
	return bone_names.size() - 1


func bone(title: String) -> int:
	return bone_names.find(title)


func _four_legged_body() -> void:
	var heavy: bool = _spec.rig == Specs.Rig.HEAVY
	var water: bool = _spec.rig == Specs.Rig.AQUATIC
	var g: float = _spec.girth * (1.22 if heavy else 1.0)
	var l: float = _spec.leg * (1.42 if heavy else 1.0)
	_bone("root", "", Vector3.ZERO)
	var pelvis: int = _bone("pelvis", "root", Vector3(0, 0.52, -0.30))
	var chest: int = _bone("chest", "pelvis", Vector3(0, 0.56, 0.05))
	var neck: int = _bone("neck_01", "chest", Vector3(0, 0.70, 0.26))
	_bone("head", "neck_01", Vector3(0, 0.98, 0.38))
	_belly(_skin.limb(Vector3(0, 0.53, -0.32), Vector3(0, 0.57, 0.14), 0.29 * g, 0.31 * g, chest, _spec.skin), Vector3(0, -0.8, 0.6), 0.35)
	_skin.ball(Vector3(0, 0.53, -0.36), Vector3(0.30, 0.29, 0.28) * g, pelvis, _spec.skin)
	_belly(_skin.limb(Vector3(0, 0.66, 0.22), Vector3(0, 1.02, 0.36), 0.225 * g, 0.19, neck, _spec.skin), Vector3(0, -0.15, 1), 0.45)
	for side: float in [1.0, -1.0]:
		var tag: String = "l" if side > 0 else "r"
		for front: bool in [true, false]:
			var hip: Vector3 = Vector3(side * (0.21 if front else 0.23) * g, 0.42, 0.17 if front else -0.38)
			var knee: Vector3 = Vector3(side * (0.255 if front else 0.27) * g, 0.24, 0.18 if front else -0.42)
			var foot: Vector3 = Vector3(side * (0.265 if front else 0.28) * g, 0.085, 0.24 if front else -0.36)
			var stem: String = ("fin_" if water else "leg_") + ("f" if front else "h") + tag
			var upper: int = _bone(stem + "_upper", "chest" if front else "pelvis", hip)
			var lower: int = _bone(stem + "_lower", stem + "_upper", knee)
			_skin.limb(hip, knee, (0.135 if front else 0.165) * l, 0.115 * l, upper, _spec.skin)
			_skin.limb(knee, foot, 0.11 * l, 0.105 * l, lower, _spec.skin)
			_skin.ball(foot + Vector3(0, -0.005, 0.03), Vector3(0.125 * l, 0.08, 0.155 * l), lower, _spec.skin.lerp(_spec.belly, 0.12))
			builder.bone = lower
			for toe: int in 3:
				var spread: float = (toe - 1) * 0.075 * l
				if water:
					builder.blade(_spec.wing, _spec.wing.lightened(0.2), foot + Vector3(spread * 0.8, -0.03, 0.10 * l), Vector3(spread * 2.5 + side * 0.12, -0.05, 1), Vector3.UP, 0.17, 0.07)
				else:
					builder.ellipsoid(CLAW, foot + Vector3(spread, -0.04, 0.165 * l - absf(spread) * 0.4), Vector3(0.028, 0.03, 0.045) * l, Basis.IDENTITY, 5, 3)
	var tail: Array[Vector3] = [Vector3(0, 0.50, -0.56), Vector3(0.03, 0.36, -0.86), Vector3(0.12, 0.32, -1.12), Vector3(0.25, 0.42, -1.32), Vector3(0.33, 0.62, -1.40)]
	_tail_chain(tail, 0.205 * g, 0.07 if not heavy else 0.10, "pelvis")
	_spine.assign([Vector3(0, 1.02, 0.36), Vector3(0, 0.72, 0.16), Vector3(0, 0.55, -0.12), Vector3(0, 0.53, -0.40)] + tail)
	_spine_radius = PackedFloat32Array([0.19, 0.28 * g, 0.30 * g, 0.29 * g, 0.205 * g, 0.17 * g, 0.13 * g, 0.10 * g, 0.07])
	_spine_bones = PackedInt32Array([neck, chest, chest, pelvis, bone("tail_01"), bone("tail_02"), bone("tail_03"), bone("tail_04"), bone("tail_04")])
	_head = _head_at("head", Vector3(0, 1.22, 0.48), 1.0)


func _tail_chain(path: Array[Vector3], from_radius: float, to_radius: float, parent: String) -> void:
	for i: int in path.size() - 1:
		var title: String = "tail_%02d" % (i + 1)
		var index: int = _bone(title, parent, path[i])
		var a: float = lerpf(from_radius, to_radius, float(i) / (path.size() - 1))
		var b: float = lerpf(from_radius, to_radius, float(i + 1) / (path.size() - 1))
		_belly(_skin.limb(path[i], path[i + 1], a, b, index, _spec.skin), Vector3.DOWN, 0.55)
		parent = title


func _serpent_body() -> void:
	_bone("root", "", Vector3.ZERO)
	# Gốc xoay đặt ở khúc chạm đất: phía trên là cổ, phía sau là thân cuộn.
	var rise: Array[Vector3] = [Vector3(0, 0.21, 0.10), Vector3(0, 0.46, 0.22), Vector3(0, 0.74, 0.24), Vector3(0, 1.04, 0.26)]
	var coil: Array[Vector3] = [Vector3(0.0, 0.21, 0.10), Vector3(0.24, 0.18, -0.14), Vector3(0.60, 0.17, -0.22), Vector3(0.84, 0.16, -0.56), Vector3(0.70, 0.15, -0.98), Vector3(0.26, 0.15, -1.18), Vector3(-0.22, 0.14, -1.10),
		Vector3(-0.58, 0.12, -0.80), Vector3(-0.72, 0.12, -0.38), Vector3(-0.80, 0.20, -0.04), Vector3(-0.95, 0.38, 0.16)]
	var parent: String = "root"
	for i: int in 4:
		var title: String = "spine_%02d" % (4 - i)
		_bone(title, parent, rise[i])
		parent = title
	_bone("head", "spine_01", rise[3])
	for i: int in 3:
		_belly(_skin.limb(rise[i], rise[i + 1], 0.205 - i * 0.004, 0.201 - i * 0.004, bone("spine_%02d" % (4 - i)), _spec.skin), Vector3(0, 0, 1), 0.45)
	parent = "spine_04"
	for i: int in coil.size() - 1:
		var title: String = "spine_%02d" % (5 + i)
		var index: int = _bone(title, parent, coil[i])
		_belly(_skin.limb(coil[i], coil[i + 1], lerpf(0.19, 0.05, i / 10.0), lerpf(0.19, 0.05, (i + 1) / 10.0), index, _spec.skin), Vector3.DOWN, 0.3)
		parent = title
	_spine.assign([rise[3], rise[2], rise[1]] + coil.slice(1))
	_spine_radius = PackedFloat32Array([0.19, 0.20, 0.215])
	_spine_bones = PackedInt32Array([bone("spine_01"), bone("spine_02"), bone("spine_03")])
	for i: int in range(1, coil.size()):
		_spine_radius.append(lerpf(0.19, 0.05, i / 10.0))
		_spine_bones.append(bone("spine_%02d" % mini(5 + i, 14)))
	_head = _head_at("head", Vector3(0, 1.26, 0.38), 0.94)


func _bird_body() -> void:
	var g: float = _spec.girth
	_bone("root", "", Vector3.ZERO)
	var pelvis: int = _bone("pelvis", "root", Vector3(0, 0.56, -0.10))
	var chest: int = _bone("chest", "pelvis", Vector3(0, 0.72, 0.0))
	var neck: int = _bone("neck_01", "chest", Vector3(0, 0.95, 0.10))
	_bone("head", "neck_01", Vector3(0, 1.08, 0.14))
	_belly(_skin.ball(Vector3(0, 0.55, -0.06), Vector3(0.34, 0.31, 0.36) * g, pelvis, _spec.skin), Vector3(0, -0.35, 1), 0.2)
	_belly(_skin.ball(Vector3(0, 0.76, 0.04), Vector3(0.31, 0.32, 0.30) * g, chest, _spec.skin), Vector3(0, -0.1, 1), 0.2)
	_belly(_skin.limb(Vector3(0, 0.90, 0.08), Vector3(0, 1.12, 0.16), 0.22, 0.20, neck, _spec.skin), Vector3(0, 0, 1), 0.4)
	var shank: Color = _spec.horn_color.lerp(Color("e8a24a"), 0.55) if _spec.beak else _spec.skin.darkened(0.12)
	for side: float in [1.0, -1.0]:
		var tag: String = "l" if side > 0 else "r"
		var hip: Vector3 = Vector3(side * 0.17 * g, 0.40, -0.02)
		var knee: Vector3 = Vector3(side * 0.18 * g, 0.24, 0.02)
		var foot: Vector3 = Vector3(side * 0.18 * g, 0.05, 0.0)
		var thigh: int = _bone("leg_%s_thigh" % tag, "pelvis", hip)
		var shin: int = _bone("leg_%s_shin" % tag, "leg_%s_thigh" % tag, knee)
		_skin.limb(hip, knee, 0.15 * _spec.leg, 0.095, thigh, _spec.skin)
		builder.bone = shin
		builder.tube([knee, foot], [0.058, 0.05], shank, shank, 7)
		for toe: int in 3:
			var turn: float = (toe - 1) * 0.55
			builder.tube([foot, foot + Vector3(sin(turn) * 0.11, -0.005, cos(turn) * 0.11), foot + Vector3(sin(turn) * 0.2, -0.03, cos(turn) * 0.2)], [0.048, 0.042, 0.018], shank, CLAW, 6)
	var tail: Array[Vector3] = [Vector3(0, 0.50, -0.36), Vector3(0, 0.52, -0.56), Vector3(0, 0.60, -0.72)]
	_tail_chain(tail, 0.17 * g, 0.08, "pelvis")
	_spine.assign([Vector3(0, 1.05, 0.10), Vector3(0, 0.80, 0.0), Vector3(0, 0.58, -0.12)] + tail)
	_spine_radius = PackedFloat32Array([0.20, 0.30 * g, 0.36 * g, 0.17 * g, 0.12, 0.08])
	_spine_bones = PackedInt32Array([neck, chest, pelvis, bone("tail_01"), bone("tail_02"), bone("tail_02")])
	_head = _head_at("head", Vector3(0, 1.32, 0.22), 1.0)


func _belly(part: Sculpt.Part, side: Vector3, edge: float) -> void:
	part.belly = _spec.belly
	part.belly_side = side.normalized()
	part.belly_edge = edge


func _head_at(title: String, center: Vector3, size: float) -> Transform3D:
	builder.bone = bone(title)
	return Transform3D(Basis.from_euler(Vector3(deg_to_rad(HEAD_TILT), 0, 0)).scaled(Vector3.ONE * size * _spec.head), center)


# ── Đầu ─────────────────────────────────────────────────────────────────────

func _on_head(x: float, y: float, z: float) -> Vector3:
	return _head * Vector3(x, y, z)


func _head_skin() -> void:
	var size: float = _head.basis.x.length()
	var turn: Basis = _head.basis.orthonormalized()
	var skull: int = bone("head")
	_skin.ball(_on_head(0, 0.02, 0), Vector3(0.40, 0.35, 0.36) * size, skull, _spec.skin, turn)
	for side: float in [-1.0, 1.0]:
		_skin.ball(_on_head(side * 0.19, -0.11, 0.12), Vector3(0.20, 0.17, 0.20) * size, skull, _spec.skin, turn)
		_skin.stain(_on_head(side * 0.33, -0.09, 0.27), 0.13 * size, BLUSH)
	if not _spec.beak:
		_belly(_skin.ball(_on_head(0, -0.12, 0.30), Vector3(0.235, 0.155, 0.19) * size, skull, _spec.skin.lightened(0.07), turn), turn * Vector3(0, -1, 0.25), 0.4)


func _face() -> void:
	var eyes: int = _bone("eyes", "head", _on_head(0, 0.09, 0.0))
	var lids: int = _bone("lids", "head", _on_head(0, 0.09, 0.0))
	var size: float = _head.basis.x.length()
	for side: float in [-1.0, 1.0]:
		var out: Vector3 = (_head.basis * Vector3(side * 0.34, 0.24, 1)).normalized()
		var spot: Vector3 = _skin.surface(_on_head(side * 0.185, 0.085, 0.0) + out * 0.7, out)
		var look: Basis = _facing(out)
		builder.bone = lids
		var lash: PackedVector3Array = []
		for i: int in 4:
			var bow: float = i / 1.5 - 1.0
			var at: Vector3 = spot + (look.x * bow * 0.095 + look.y * (bow * bow * 0.045 - 0.05)) * size
			lash.append(_skin.surface(at + out * 0.3, out) + out * 0.012)
		builder.tube(lash, [0.004, 0.016, 0.016, 0.004], PUPIL, PUPIL, 3)
		builder.bone = eyes
		builder.dome(WHITE, spot - out * 0.03 * size, Vector3(0.125, 0.150, 0.062) * size, look, 14, 3)
		builder.zone = 0.25
		builder.dome(_spec.horn_color.lerp(Color("6b3f22"), 0.72), spot + out * 0.010 * size - look.x * side * 0.014, Vector3(0.096, 0.122, 0.036) * size, look, 12)
		builder.zone = 0.0
		builder.dome(PUPIL, spot + out * 0.018 * size - look.x * side * 0.016, Vector3(0.072, 0.096, 0.036) * size, look, 12)
		builder.dome(Color.WHITE, spot + out * 0.046 * size - look.x * 0.028 + look.y * 0.045, Vector3(0.034, 0.038, 0.014) * size, look, 7, 1)
		builder.dome(Color.WHITE, spot + out * 0.046 * size + look.x * 0.022 - look.y * 0.034, Vector3(0.016, 0.018, 0.010) * size, look, 6, 1)
	builder.bone = bone("head")
	if _spec.beak:
		var beak: Color = _spec.horn_color.lerp(Color("f0a43c"), 0.5)
		builder.tube([_on_head(0, -0.04, 0.27), _on_head(0, -0.055, 0.40), _on_head(0, -0.13, 0.50)], [0.115 * size, 0.085 * size, 0.0], beak, beak.darkened(0.08), 8, 0.8)
		return
	var front: Vector3 = _head.basis.orthonormalized() * Vector3(0, -0.28, 1).normalized()
	var lip: Vector3 = _skin.surface(_on_head(0, -0.165, 0.2) + front * 0.6, front)
	builder.dome(MOUTH, lip - front * 0.006, Vector3(0.135, 0.052, 0.022) * size, _facing(front), 12)
	builder.dome(TONGUE, lip + front * 0.004 - Vector3(0, 0.02, 0), Vector3(0.080, 0.026, 0.020) * size, _facing(front), 9)
	for side: float in [-1.0, 1.0]:
		var nose: Vector3 = (_head.basis * Vector3(side * 0.3, 0.55, 1)).normalized()
		builder.dome(_spec.skin.darkened(0.45), _skin.surface(_on_head(side * 0.075, -0.07, 0.3) + nose * 0.5, nose), Vector3(0.024, 0.017, 0.010) * size, _facing(nose), 6, 1)
		builder.tube([lip + _facing(front).x * side * 0.085 * size + Vector3(0, 0.035, 0) * size + front * 0.012, lip + _facing(front).x * side * 0.085 * size + front * 0.02 - Vector3(0, 0.018, 0) * size], [0.020 * size, 0.0], WHITE, WHITE, 5)


## Hệ trục có Z hướng ra ngoài, Y gần thẳng đứng.
static func _facing(out: Vector3) -> Basis:
	var x: Vector3 = Vector3.UP.cross(out).normalized()
	return Basis(x, out.cross(x), out)


func _horns() -> void:
	builder.bone = _bone("horns", "head", _on_head(0, 0.27, -0.05))
	var size: float = _head.basis.x.length()
	var color: Color = _spec.horn_color
	var tip: Color = color.lightened(0.22)
	if _spec.horn == Specs.Horn.MUSHROOM:
		builder.ellipsoid(Color("f7e6da"), _on_head(0, 0.31, -0.10), Vector3(0.36, 0.07, 0.34) * size, _head.basis.orthonormalized(), 8, 3)
		builder.ellipsoid(color, _on_head(0, 0.36, -0.12), Vector3(0.45, 0.24, 0.41) * size, _head.basis.orthonormalized(), 13, 5)
		for dot: Vector3 in [Vector3(0, 0.33, 0.95), Vector3(0.62, 0.55, 0.55), Vector3(-0.62, 0.6, 0.5), Vector3(0.1, 1, 0.12), Vector3(-0.85, 0.35, -0.2), Vector3(0.8, 0.4, -0.35), Vector3(-0.25, 0.8, -0.55), Vector3(0.35, 0.5, -0.85)]:
			var out: Vector3 = dot.normalized()
			var place: Vector3 = _on_head(out.x * 0.445, 0.36 + out.y * 0.235, -0.12 + out.z * 0.405)
			builder.dome(Color("fff1e4"), place, Vector3(0.085, 0.085, 0.018) * size, _facing((_head.basis * Vector3(out.x / 0.45, out.y / 0.24, out.z / 0.41)).normalized()), 7)
		return
	if _spec.horn == Specs.Horn.NONE:
		for i: int in 7:
			var turn: float = (i - 3) * 0.36
			builder.blade(_spec.accent.darkened(0.08), _spec.accent.lightened(0.25), _on_head(sin(turn) * 0.15, 0.30, -0.02), _head.basis * Vector3(sin(turn), cos(turn), -0.12), _head.basis * Vector3(0, 0.15, 1), (0.50 - absf(turn) * 0.13) * size, 0.10 * size)
		return
	for side: float in [-1.0, 1.0]:
		match _spec.horn:
			Specs.Horn.ANTLER:
				var fork: Vector3 = _on_head(side * 0.29, 0.50, -0.08)
				builder.tube([_on_head(side * 0.17, 0.26, -0.04), _on_head(side * 0.22, 0.38, -0.06), fork, _on_head(side * 0.27, 0.68, -0.10)], [0.062 * size, 0.052 * size, 0.046 * size, 0.014], color, tip, 7)
				builder.tube([fork - (fork - _on_head(side * 0.22, 0.38, -0.06)) * 0.25, _on_head(side * 0.40, 0.57, -0.06), _on_head(side * 0.45, 0.67, -0.05)], [0.042 * size, 0.034 * size, 0.012], color, tip, 6)
				if _spec.leafy:
					for leaf: Vector3 in [Vector3(0.46, 0.68, -0.05), Vector3(0.27, 0.69, -0.10)]:
						builder.blade(_spec.accent.darkened(0.12), _spec.accent, _on_head(side * leaf.x, leaf.y - 0.03, leaf.z), _head.basis * Vector3(side * 0.9, 0.55, 0.15), _head.basis * Vector3(0, 0.8, 1), 0.19 * size, 0.062 * size)
			Specs.Horn.BULL:
				var path: PackedVector3Array = [_on_head(side * 0.17, 0.25, -0.05), _on_head(side * 0.26, 0.38, -0.08), _on_head(side * 0.32, 0.51, -0.10), _on_head(side * 0.31, 0.64, -0.08)]
				builder.tube(path, [0.088 * size, 0.074 * size, 0.050 * size, 0.0], color, tip, 8)
				for ring: int in 2:
					var at: Vector3 = path[ring].lerp(path[ring + 1], 0.62)
					var along: Vector3 = (path[ring + 1] - path[ring]).normalized() * 0.013
					builder.tube([at - along, at + along], [0.083 * size - ring * 0.016, 0.081 * size - ring * 0.016], color.darkened(0.14), color.darkened(0.14), 8)
			Specs.Horn.CURL:
				var path: PackedVector3Array = [_on_head(side * 0.16, 0.26, -0.04), _on_head(side * 0.20, 0.44, -0.06)]
				var radii: PackedFloat32Array = [0.055 * size, 0.050 * size]
				for i: int in 9:
					var turn: float = PI - i * 0.72
					var reach: float = 0.145 - i * 0.013
					path.append(_on_head(side * (0.335 + cos(turn) * reach), 0.50 + sin(turn) * reach, -0.06))
					radii.append((0.046 - i * 0.0035) * size)
				builder.tube(path, radii, color, tip, 6)
			Specs.Horn.CRYSTAL:
				builder.gem(color, _on_head(side * 0.17, 0.24, -0.05), _head.basis * Vector3(side * 0.42, 1, -0.12), 0.082 * size, 0.42 * size)
				builder.gem(color.darkened(0.05), _on_head(side * 0.24, 0.27, -0.06), _head.basis * Vector3(side * 1.1, 0.9, -0.1), 0.052 * size, 0.25 * size, 5)
	# Mào giữa trán.
	builder.blade(_spec.accent.darkened(0.1), _spec.accent.lightened(0.15), _on_head(0, 0.30, 0.08), _head.basis * Vector3(0, 1, -0.35), _head.basis * Vector3(0, 0.35, 1), 0.23 * size, 0.075 * size,
		[Vector2(0, 0.7), Vector2(0.3, 1.0), Vector2(0.7, 0.6), Vector2(1, 0)], 0.55)


func _ears() -> void:
	builder.bone = bone("head")
	var size: float = _head.basis.x.length()
	for side: float in [-1.0, 1.0]:
		var root: Vector3 = _on_head(side * 0.35, 0.08, -0.06)
		var face: Vector3 = _head.basis * Vector3(side * 0.15, 0.25, 1)
		if _spec.rig == Specs.Rig.AQUATIC:
			_fan(root, [_head.basis * Vector3(side * 0.7, 0.75, -0.25), _head.basis * Vector3(side, 0.28, -0.25), _head.basis * Vector3(side, -0.18, -0.2), _head.basis * Vector3(side * 0.7, -0.5, -0.1)], PackedFloat32Array([0.32 * size, 0.37 * size, 0.31 * size, 0.2 * size]), _spec.wing, _spec.skin, face)
			continue
		if _spec.beak or _spec.horn == Specs.Horn.NONE:
			for i: int in 3:
				builder.zone = 1.0
				builder.blade(_spec.skin.lightened(0.05), _spec.skin.lightened(0.2), _on_head(side * 0.33, -0.08 + i * 0.1, 0.0), _head.basis * Vector3(side, 0.35 - i * 0.05, -0.3), face, 0.16 * size, 0.06 * size)
			builder.zone = 0.0
			continue
		builder.zone = 1.0
		builder.blade(_spec.skin, _spec.skin.darkened(0.06), root, _head.basis * Vector3(side, 0.40, -0.18), face, 0.34 * size, 0.115 * size)
		builder.zone = 0.0
		builder.blade(_spec.wing.lerp(Color("f3b9a4"), 0.4), _spec.wing, root + face.normalized() * 0.018 + _head.basis * Vector3(side * 0.04, 0.012, 0), _head.basis * Vector3(side, 0.40, -0.18), face, 0.24 * size, 0.07 * size)
		for i: int in 3:
			builder.blade(_spec.skin.darkened(0.03), _spec.accent, _on_head(side * (0.335 - i * 0.02), -0.05 - i * 0.075, 0.03 + i * 0.02), _head.basis * Vector3(side, -0.12 - i * 0.18, -0.15), face, (0.125 - i * 0.015) * size, 0.048 * size, [Vector2(0, 1.0), Vector2(0.5, 0.65), Vector2(1, 0)], 0.35)
	if _spec.tail == Specs.Tail.CURL:
		for side: float in [-1.0, 1.0]:
			builder.tube([_on_head(side * 0.18, -0.13, 0.40), _on_head(side * 0.36, -0.16, 0.42), _on_head(side * 0.50, -0.05, 0.34), _on_head(side * 0.62, -0.09, 0.26)], [0.022, 0.020, 0.016, 0.004], _spec.wing, _spec.wing.lightened(0.2), 5)


## Quạt vây: các tia cứng nối bằng màng.
func _fan(hub: Vector3, rays: Array[Vector3], lengths: PackedFloat32Array, web: Color, ray_color: Color, face: Vector3) -> void:
	var rim: PackedVector3Array = []
	for i: int in rays.size():
		var end: Vector3 = hub + rays[i].normalized() * lengths[i]
		if i > 0:
			rim.append((rim[-1] + end) / 2 * 0.86 + hub * 0.14)
		rim.append(end)
		builder.tube([hub, end], [0.022, 0.006], ray_color, web, 5)
	builder.membrane(web, web.lightened(0.18), hub, rim, face)


# ── Lưng, đuôi, cánh ────────────────────────────────────────────────────────

func _back() -> void:
	var along: Curve3D = Curve3D.new()
	for place: Vector3 in _spine:
		along.add_point(place)
	var total: float = along.get_baked_length()
	var serpent: bool = _spec.rig == Specs.Rig.SERPENT
	var count: int = 11 if serpent else (6 if _spec.rig == Specs.Rig.FEATHERED else 8)
	for i: int in count:
		var offset: float = total * lerpf(0.05, 0.88, float(i) / (count - 1))
		var place: Vector3 = along.sample_baked(offset)
		var ahead: Vector3 = (along.sample_baked(minf(offset + 0.05, total)) - along.sample_baked(maxf(offset - 0.05, 0))).normalized()
		var up: Vector3 = Vector3(0, 0, -1) if serpent and i < 3 else Vector3.UP
		up = (up - ahead * up.dot(ahead)).normalized()
		var nearest: int = 0
		for k: int in _spine.size():
			if _spine[k].distance_to(place) < _spine[nearest].distance_to(place):
				nearest = k
		builder.bone = _spine_bones[nearest]
		var root: Vector3 = _skin.surface(place + up * (_spine_radius[nearest] + 0.12), up) - up * 0.02
		var size: float = lerpf(1.0, 0.5, float(i) / (count - 1)) * (0.8 if serpent else 1.0)
		var side: Vector3 = ahead.cross(up)
		match _spec.back:
			Specs.Back.LEAVES:
				builder.blade(_spec.accent.darkened(0.12), _spec.accent.lightened(0.12), root, up * 0.75 + ahead, up - ahead * 0.5, 0.24 * size, 0.085 * size)
			Specs.Back.SPIKES:
				builder.blade(_spec.accent.darkened(0.08), _spec.accent.lightened(0.2), root, up + ahead * 0.55, side, 0.20 * size, 0.085 * size, [Vector2(0, 1.0), Vector2(0.45, 0.62), Vector2(1, 0)], 0.42)
			Specs.Back.PLATES:
				builder.rock(_spec.accent, root + up * 0.01, Vector3(0.17, 0.085, 0.14) * size, i * 3 + 5, i * 0.7)
				if i < 4 and i > 0:
					for flank: float in [-1.0, 1.0]:
						builder.rock(_spec.accent.darkened(0.06), _skin.surface(place + (up + side * flank * 1.1).normalized() * 0.7, (up + side * flank * 1.1).normalized()), Vector3(0.11, 0.07, 0.11), i * 7 + 11, i)
			Specs.Back.GEMS:
				var tone: Color = _spec.mark_color if _spec.mark == Specs.Mark.GEMS else _spec.accent
				builder.gem(tone, root - up * 0.02, up + ahead * 0.35, 0.062 * size, 0.27 * size, 5)
				if i % 2 == 1:
					builder.gem(tone.darkened(0.06), root - up * 0.03 + side * 0.09 * size, up + side * 0.7 + ahead * 0.2, 0.042 * size, 0.16 * size, 5)
			Specs.Back.FIN:
				builder.blade(_spec.wing.lerp(_spec.accent, 0.5), _spec.wing.lightened(0.2), root, up + ahead * 0.9, side, 0.25 * size, 0.095 * size, [Vector2(0, 1.0), Vector2(0.4, 0.85), Vector2(0.75, 0.5), Vector2(1, 0)], 0.16)


func _tail() -> void:
	var end: Vector3 = _spine[-1]
	var along: Vector3 = (_spine[-1] - _spine[-2]).normalized()
	var face: Vector3 = Vector3(-0.35, 0.45, 0.82)
	face = (face - along * face.dot(along)).normalized()
	var side: Vector3 = along.cross(face)
	builder.bone = _bone("tip", bone_names[_spine_bones[-1]], end)
	var a: Color = _spec.accent
	match _spec.tail:
		Specs.Tail.LEAF:
			builder.blade(a.darkened(0.15), a.lightened(0.1), end - along * 0.04, along, face, 0.46, 0.17, [Vector2(0, 0.12), Vector2(0.25, 0.85), Vector2(0.45, 1.0), Vector2(0.75, 0.55), Vector2(1, 0)])
			builder.blade(a.darkened(0.22), a, end - along * 0.05, along * 0.5 + side, face, 0.22, 0.08)
		Specs.Tail.MOSS:
			for i: int in 5:
				var turn: float = TAU * i / 5
				builder.ellipsoid(a.lightened(0.05 * i), end + along * (0.05 + 0.04 * (i % 2)) + (side * cos(turn) + face * sin(turn)) * 0.08, Vector3.ONE * 0.115, Basis.IDENTITY, 7, 4, 0.09, i)
			builder.ellipsoid(a.lightened(0.15), end + along * 0.18, Vector3.ONE * 0.10, Basis.IDENTITY, 7, 4, 0.09, 9)
		Specs.Tail.FERN:
			for i: int in 5:
				for flank: float in [-1.0, 1.0]:
					builder.blade(a.darkened(0.15), a.lightened(0.15), end + along * (i * 0.075 - 0.04), along * 0.55 + side * flank, face, 0.21 - i * 0.026, 0.045)
			builder.tube([end - along * 0.05, end + along * 0.36], [0.035, 0.012], _spec.skin, a, 5)
			builder.blade(a, a.lightened(0.2), end + along * 0.33, along, face, 0.15, 0.045)
		Specs.Tail.BULB:
			builder.ellipsoid(a, end + along * 0.06, Vector3(0.17, 0.14, 0.17), Basis(side, along, side.cross(along)), 12, 7)
			for i: int in 5:
				var out: Vector3 = (side * cos(i * 1.26) + face * sin(i * 1.26) + along * 0.5).normalized()
				builder.dome(Color("fff1e4"), end + along * 0.06 + out * 0.155, Vector3(0.038, 0.038, 0.012), _facing(out), 7, 1)
		Specs.Tail.ROOTS:
			for i: int in 4:
				var out: Vector3 = side * cos(i * 1.57 + 0.5) + face * sin(i * 1.57 + 0.5)
				builder.tube([end - along * 0.04, end + along * 0.12 + out * 0.07, end + along * 0.27 + out * 0.17], [0.05, 0.034, 0.008], _spec.horn_color, _spec.horn_color.lightened(0.15), 6)
			builder.blade(a.darkened(0.1), a.lightened(0.1), end + along * 0.05, along, face, 0.32, 0.12)
		Specs.Tail.FLAME:
			for flame: Vector3 in [Vector3(0.44, 0.13, 0), Vector3(0.31, 0.09, 0.45), Vector3(0.31, 0.09, -0.45)]:
				builder.tube([end - along * 0.04, end + (along + side * flame.z).normalized() * flame.x * 0.35, end + (along + side * flame.z * 0.8).normalized() * flame.x * 0.7, end + (along + side * flame.z * 0.4).normalized() * flame.x], [0.05, flame.y, flame.y * 0.55, 0.0], Color("f4702e"), Color("ffd45a"), 7)
		Specs.Tail.TUFT:
			for i: int in 6:
				var out: Vector3 = side * cos(i * 1.05) + face * sin(i * 1.05)
				builder.ellipsoid(_spec.belly.lerp(_spec.wing, 0.12 * (i % 3)), end + along * 0.05 + out * 0.09, Vector3.ONE * 0.105, Basis.IDENTITY, 7, 4)
			builder.ellipsoid(_spec.belly, end + along * 0.17, Vector3.ONE * 0.12, Basis.IDENTITY, 7, 4)
		Specs.Tail.BOLT:
			var before: Transform3D = builder.at
			builder.at = Transform3D(Basis(side, along, side.cross(along)), end - along * 0.04)
			builder.slab(_spec.mark_color, PackedVector2Array([Vector2(-0.05, 0), Vector2(0.05, 0), Vector2(0.02, 0.15), Vector2(0.17, 0.15), Vector2(-0.02, 0.50), Vector2(0.01, 0.25), Vector2(-0.14, 0.25)]), 0.05, Vector3.ZERO)
			builder.at = before
		Specs.Tail.FAN, Specs.Tail.FEATHERS:
			var spread: float = 0.42 if _spec.tail == Specs.Tail.FAN else 0.22
			var long: float = 0.36 if _spec.tail == Specs.Tail.FAN else 0.52
			var fan_side: Vector3 = side if _spec.rig != Specs.Rig.FEATHERED else Vector3.RIGHT
			for i: int in 5:
				var turn: float = (i - 2) * spread
				builder.blade(a.darkened(0.12), a.lightened(0.18), end - along * 0.05, along * cos(turn) + fan_side * sin(turn), along.cross(fan_side), long - absf(i - 2) * 0.035, 0.088)
		Specs.Tail.FORK:
			for flank: float in [-1.0, 1.0]:
				builder.blade(a.darkened(0.12), a.lightened(0.12), end - along * 0.04, along + side * flank * 0.55, face, 0.40, 0.085, [Vector2(0, 0.4), Vector2(0.3, 1.0), Vector2(0.7, 0.55), Vector2(1, 0)], 0.2)
		Specs.Tail.ROCK:
			builder.rock(a, end + along * 0.08, Vector3.ONE * 0.22, 42)
		Specs.Tail.GEMS:
			builder.rock(a, end + along * 0.06, Vector3.ONE * 0.19, 42)
			for i: int in 5:
				var out: Vector3 = side * cos(i * 1.26) + face * sin(i * 1.26) + along * 0.5
				builder.gem(_spec.mark_color, end + along * 0.06 + out.normalized() * 0.12, out, 0.05, 0.16, 5)
		Specs.Tail.LAVA:
			builder.rock(_spec.mark_color, end + along * 0.08, Vector3.ONE * 0.185, 42)
			for i: int in 6:
				var out: Vector3 = (side * cos(i * 1.05) + face * sin(i * 1.05) + along * (0.6 if i % 2 == 0 else -0.35)).normalized()
				builder.rock(a, end + along * 0.08 + out * 0.125, Vector3.ONE * 0.095, 50 + i)
		Specs.Tail.FLAT:
			for i: int in 3:
				builder.blade(a.darkened(0.12 - i * 0.06), a.lightened(0.05 * i), end + along * (i * 0.09 - 0.06), along, face, 0.30, 0.17 - i * 0.025, [Vector2(0, 0.55), Vector2(0.4, 1.0), Vector2(0.8, 0.7), Vector2(1, 0)], 0.3)
		Specs.Tail.ICE:
			for i: int in 6:
				var out: Vector3 = side * cos(i * 1.26) + face * sin(i * 1.26) + along * 0.8 if i < 5 else along
				builder.gem(_spec.horn_color, end - along * 0.03, out, 0.07, 0.27 if i < 5 else 0.36, 5)
		Specs.Tail.FIN:
			_fan(end - along * 0.06, [along * 0.55 + side, along + side * 0.5, along, along - side * 0.5, along * 0.55 - side], PackedFloat32Array([0.30, 0.40, 0.34, 0.40, 0.30]), _spec.wing, _spec.skin, face)
		Specs.Tail.TWIN_FIN:
			_fan(end - along * 0.05, [along * 0.8 + side, along * 1.6 + side, along * 3 + side], PackedFloat32Array([0.36, 0.46, 0.26]), _spec.wing, _spec.skin, face)
			_fan(end - along * 0.05, [along * 0.8 - side, along * 1.6 - side, along * 3 - side], PackedFloat32Array([0.36, 0.46, 0.26]), _spec.wing, _spec.skin, face)
		Specs.Tail.CURL:
			var path: PackedVector3Array = []
			var radii: PackedFloat32Array = []
			for i: int in 10:
				var turn: float = -PI / 2 + i * 0.62
				var reach: float = 0.17 - i * 0.012
				path.append(end + along * (0.17 + sin(turn) * reach) + side * cos(turn) * reach)
				radii.append(0.05 - i * 0.004)
			builder.tube(path, radii, _spec.skin, a, 6)
		Specs.Tail.STAR:
			var outline: PackedVector2Array = []
			for i: int in 10:
				outline.append(Vector2(sin(PI * i / 5), cos(PI * i / 5)) * (0.20 if i % 2 == 0 else 0.095) + Vector2(0, 0.17))
			builder.at = Transform3D(Basis(side, along, side.cross(along)), end)
			builder.slab(_spec.mark_color, outline, 0.09, Vector3.ZERO)
			builder.at = Transform3D.IDENTITY
		Specs.Tail.MOON:
			var outline: PackedVector2Array = []
			for i: int in 11:
				var turn: float = lerpf(-2.3, 2.3, i / 10.0)
				outline.append(Vector2(cos(turn), sin(turn)) * 0.22 + Vector2(-0.12, 0.19))
			for i: int in range(9, 0, -1):
				var turn: float = lerpf(-2.0, 2.0, i / 10.0)
				outline.append(Vector2(cos(turn), sin(turn)) * 0.175 + Vector2(-0.175, 0.19))
			builder.at = Transform3D(Basis(side, along, side.cross(along)), end)
			builder.slab(_spec.horn_color, outline, 0.08, Vector3.ZERO)
			builder.at = Transform3D.IDENTITY


func _bat_wings() -> void:
	for side: float in [1.0, -1.0]:
		var tag: String = "l" if side > 0 else "r"
		var root: Vector3 = Vector3(side * 0.20, 0.76, -0.02)
		var elbow: Vector3 = Vector3(side * 0.52, 1.06, -0.20)
		var wrist: Vector3 = Vector3(side * 0.86, 1.28, -0.26)
		var upper: int = _bone("wing_%s_upper" % tag, "chest", root)
		var fore: int = _bone("wing_%s_fore" % tag, "wing_%s_upper" % tag, elbow)
		var face: Vector3 = Vector3(-side * 0.25, 0.35, 1)
		var arm: Color = _spec.skin.darkened(0.06)
		builder.bone = upper
		builder.zone = 1.0
		builder.tube([root, elbow], [0.062, 0.048], arm, arm, 7)
		builder.zone = 0.0
		var tips: PackedVector3Array = [Vector3(side * 1.18, 0.92, -0.40), Vector3(side * 0.86, 0.70, -0.46), Vector3(side * 0.52, 0.62, -0.42)]
		var inner: Vector3 = Vector3(side * 0.20, 0.60, -0.28)
		builder.membrane(_spec.wing, _spec.wing.darkened(0.05), elbow, [root, inner, (inner + tips[2]) / 2 + Vector3(0, 0.07, 0.02), tips[2]], face)
		builder.bone = fore
		builder.zone = 1.0
		builder.tube([elbow, wrist], [0.050, 0.036], arm, arm, 7)
		builder.zone = 0.0
		builder.tube([wrist, wrist + Vector3(side * 0.03, 0.12, 0.03)], [0.030, 0.0], CLAW, CLAW, 5)
		builder.membrane(_spec.wing, _spec.wing.lightened(0.10), wrist, [tips[0], (tips[0] + tips[1]) / 2 + Vector3(0, 0.10, 0), tips[1], (tips[1] + tips[2]) / 2 + Vector3(0, 0.09, 0), tips[2], elbow], face)
		for tip: Vector3 in tips:
			builder.zone = 1.0
			builder.tube([wrist if tip != tips[2] else elbow, tip], [0.026, 0.008], arm, arm, 5)
			builder.zone = 0.0


func _bird_wings() -> void:
	var first: int = builder.points.size()
	for side: float in [1.0, -1.0]:
		var tag: String = "l" if side > 0 else "r"
		var root: Vector3 = Vector3(side * 0.27 * _spec.girth, 0.86, -0.02)
		var elbow: Vector3 = Vector3(side * 0.55, 0.98, -0.12)
		var wrist: Vector3 = Vector3(side * 0.82, 0.98, -0.20)
		var upper: int = _bone("wing_%s_upper" % tag, "chest", root)
		var lower: int = _bone("wing_%s_lower" % tag, "wing_%s_upper" % tag, elbow)
		var face: Vector3 = Vector3(0, 0.45, 1)
		for row: int in 2:
			var count: int = 7 if row == 0 else 6
			for i: int in count:
				var t: float = float(i) / (count - 1)
				var place: Vector3 = root.lerp(elbow, t * 2) if t < 0.5 else elbow.lerp(wrist, t * 2 - 1)
				builder.bone = upper if t < 0.5 else lower
				var fall: Vector3 = Vector3(side * lerpf(0.15, 1.1, t * t), -1.0 + 0.55 * t * t, -0.25)
				var tone: Color = _spec.wing if row == 0 else _spec.skin
				builder.zone = float(row)
				builder.blade(tone.lerp(_spec.skin, 0.35 if row == 0 else 0.0), tone, place - Vector3(0, 0.02, 0.02 * (1 - row)) + face * 0.022 * row, fall, face, (0.46 if row == 0 else 0.25) * lerpf(0.8, 1.05, t), 0.082 if row == 0 else 0.075,
					[Vector2(0, 0.5), Vector2(0.5, 1.0), Vector2(0.85, 0.8), Vector2(1, 0.15)])
		builder.bone = upper
		builder.zone = 1.0
		builder.tube([root, elbow], [0.085, 0.066], _spec.skin, _spec.skin, 7)
		builder.bone = lower
		builder.tube([elbow, wrist], [0.066, 0.040], _spec.skin, _spec.skin.lightened(0.05), 7)
		builder.zone = 0.0
	# Cánh che gần hết sườn nên hoa văn sườn của loài chim nằm trên lông cánh.
	for i: int in range(first, builder.points.size()):
		if builder.zones[i] > 0:
			var spot: Vector3 = builder.points[i]
			builder.guides[i] = Vector2(clampf(remap(spot.y, 1.1, 0.5, 0.1, 0.55), 0.1, 0.55), clampf(remap(absf(spot.x), 0.25, 0.9, 0.28, 0.58), 0.28, 0.58))


# ── Hoa văn ─────────────────────────────────────────────────────────────────

func _skin_marks() -> void:
	if _spec.mark == Specs.Mark.LAVA:
		for spot: Vector3 in [Vector3(0.24, 0.66, -0.1), Vector3(-0.24, 0.66, -0.1), Vector3(0.28, 0.6, -0.42), Vector3(-0.28, 0.6, -0.42)]:
			_skin.stain(spot * 1.12, 0.13, Color(_spec.mark_color, 0.75))
	if _spec.rig == Specs.Rig.FOREST and _spec.tail == Specs.Tail.MOSS:
		for side: float in [-1.0, 1.0]:
			_skin.stain(Vector3(side * 0.3, 0.72, 0.1), 0.24, Color(_spec.accent, 0.8))


func _marks() -> void:
	builder.bone = bone("head")
	match _spec.mark:
		Specs.Mark.SPOTS:
			for spot: Vector3 in [Vector3(-0.10, 0.9, 0.62), Vector3(0.11, 0.95, 0.55), Vector3(0.0, 0.72, 0.85), Vector3(-0.24, 1, 0.35), Vector3(0.25, 1, 0.32)]:
				_dot(_on_head(0, 0, 0), _head.basis * spot, 0.036 - 0.006 * absf(spot.x), _spec.mark_color)
			if _spec.rig != Specs.Rig.FEATHERED:
				for spot: Vector3 in [Vector3(0.8, 0.8, -0.1), Vector3(-0.8, 0.8, -0.1), Vector3(0.95, 0.45, 0.2), Vector3(-0.95, 0.45, 0.2)]:
					builder.bone = bone("chest")
					_dot(Vector3(0, 0.56, -0.02), spot, 0.05, _spec.mark_color)
					builder.bone = bone("pelvis")
					_dot(Vector3(0, 0.54, -0.36), spot, 0.043, _spec.mark_color)
		Specs.Mark.BOLT:
			for side: float in [-1.0, 1.0]:
				var out: Vector3 = (_head.basis * Vector3(side * 0.36, 0.92, 0.55)).normalized()
				builder.at = Transform3D(_facing(out), _skin.surface(_on_head(0, 0, 0) + out * 0.8, out))
				builder.slab(_spec.mark_color, PackedVector2Array([Vector2(0.02, 0.11), Vector2(-0.05, 0.0), Vector2(0.0, 0.0), Vector2(-0.03, -0.11), Vector2(0.06, 0.03), Vector2(0.01, 0.03)]), 0.03, Vector3.ZERO)
				builder.at = Transform3D.IDENTITY
		Specs.Mark.GEMS:
			for spot: Vector3 in [Vector3(-0.3, 0.9, 0.6), Vector3(0.3, 0.95, 0.55), Vector3(0.0, 0.75, 0.9), Vector3(0.9, 0.35, 0.2), Vector3(-0.9, 0.35, 0.2)]:
				_dot(_on_head(0, 0, 0), _head.basis * spot, 0.036, _spec.mark_color)
		Specs.Mark.LAVA:
			for spot: Vector3 in [Vector3(-0.28, 0.9, 0.6), Vector3(0.28, 0.9, 0.6), Vector3(0.0, 0.8, 0.85)]:
				_dot(_on_head(0, 0, 0), _head.basis * spot, 0.034, _spec.mark_color)
		Specs.Mark.STARS:
			for i: int in 9:
				var spot: Vector3 = [Vector3(-0.3, 0.9, 0.6), Vector3(0.28, 0.95, 0.5), Vector3(0.05, 0.75, 0.85)][i % 3]
				if i < 3:
					_dot(_on_head(0, 0, 0), _head.basis * spot, 0.03, _spec.mark_color)
				else:
					var k: int = 3 + i - 3
					builder.bone = _spine_bones[k]
					_dot(_spine[k], Vector3(0.5 if i % 2 == 0 else -0.4, 1, 0.2), 0.034, _spec.mark_color)
		Specs.Mark.SWIRL:
			for side: float in [-1.0, 1.0]:
				var path: PackedVector3Array = []
				var radii: PackedFloat32Array = []
				for i: int in 8:
					var turn: float = i * 0.75
					var reach: float = 0.03 + i * 0.012
					var out: Vector3 = (_head.basis * Vector3(side * 0.30 + side * cos(turn) * reach * 2.0, 0.85, 0.62 + sin(turn) * reach * 2.0)).normalized()
					path.append(_skin.surface(_on_head(0, 0, 0) + out * 0.8, out))
					radii.append(0.013)
				builder.tube(path, radii, _spec.mark_color, _spec.mark_color, 5)


func _dot(center: Vector3, direction: Vector3, radius: float, color: Color) -> void:
	var out: Vector3 = direction.normalized()
	var place: Vector3 = _skin.surface(center + out * 0.8, out)
	builder.dome(color, place, Vector3(radius, radius, 0.014), _facing(_skin.normal_at(place)), 9, 1)
