extends RefCounted
## Nặn một loài rồng ở tuổi trưởng thành: thân liền khối, mặt, sừng, cánh, đuôi, kèm danh sách xương.
## Mặt nhìn về +Z, bàn chân ở y = 0. Tên xương theo rig trong animation_specs.json, lược bớt khớp nhỏ.

const Builder := preload("model_builder.gd")
const Sculpt := preload("sdf_sculpt.gd")
const Specs := preload("dragon_specs.gd")
const Features := preload("dragon_features.gd")

## Cỡ ô lưới da theo họ (thứ tự Specs.Rig), chọn để cả con dưới 4.500 tam giác.
const CELLS: PackedFloat32Array = [0.081, 0.084, 0.098, 0.077, 0.077, 0.079]
const WHITE: Color = Color("fffdf6")
const PUPIL: Color = Color("2a1c16")
const MOUTH: Color = Color("5a2f2c")
const CLAW: Color = Color("f6ead0")
const BLUSH: Color = Color(0.98, 0.52, 0.47, 0.34)
const HEAD_TILT: float = -20.0

var builder: Builder = Builder.new()
var bone_names: PackedStringArray = []
var bone_parents: PackedInt32Array = []
## Vị trí khớp trong không gian model; khớp nghỉ không xoay.
var bone_places: PackedVector3Array = []

var skin: Sculpt = Sculpt.new()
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
	var features: Features = Features.new(self, _spec)
	features.shape()
	_skin_marks()
	skin.mesh_into(builder, CELLS[_spec.rig] * _spec.cell)
	_guide()
	_face()
	_bone("horns", "head", on_head(0, 0.27, -0.05))
	features.dress()
	_back()
	_tail()
	match _spec.rig:
		Specs.Rig.WINGED: _bat_wings()
		Specs.Rig.FEATHERED: _bird_wings()
	_marks()
	builder.shade_corners(0.45, 0.75, 0.0, bone("eyes"))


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
	_belly(skin.limb(Vector3(0, 0.53, -0.32), Vector3(0, 0.57, 0.14), 0.29 * g, 0.31 * g, chest, _spec.skin), Vector3(0, -0.8, 0.6), 0.35)
	skin.ball(Vector3(0, 0.53, -0.36), Vector3(0.30, 0.29, 0.28) * g, pelvis, _spec.skin)
	_belly(skin.limb(Vector3(0, 0.66, 0.22), Vector3(0, 1.02, 0.36), 0.225 * g, 0.19, neck, _spec.skin), Vector3(0, -0.15, 1), 0.45)
	for side: float in [1.0, -1.0]:
		var tag: String = "l" if side > 0 else "r"
		for front: bool in [true, false]:
			var hip: Vector3 = Vector3(side * (0.21 if front else 0.23) * g, 0.42, 0.17 if front else -0.38)
			var knee: Vector3 = Vector3(side * (0.255 if front else 0.27) * g, 0.24, 0.18 if front else -0.42)
			var foot: Vector3 = Vector3(side * (0.265 if front else 0.28) * g, 0.085, 0.24 if front else -0.36)
			var stem: String = ("fin_" if water else "leg_") + ("f" if front else "h") + tag
			var upper: int = _bone(stem + "_upper", "chest" if front else "pelvis", hip)
			var lower: int = _bone(stem + "_lower", stem + "_upper", knee)
			skin.limb(hip, knee, (0.135 if front else 0.165) * l, 0.115 * l, upper, _spec.skin)
			skin.limb(knee, foot, 0.11 * l, 0.105 * l, lower, _spec.skin)
			skin.ball(foot + Vector3(0, -0.005, 0.03), Vector3(0.125 * l, 0.08, 0.155 * l), lower, _spec.skin.lerp(_spec.belly, 0.12))
			builder.bone = lower
			for toe: int in 3:
				var spread: float = (toe - 1) * 0.075 * l
				if water:
					builder.blade(_spec.wing, _spec.wing.lightened(0.2), foot + Vector3(spread * 0.8, -0.03, 0.10 * l), Vector3(spread * 2.5 + side * 0.12, 0.22, 1), Vector3.UP, 0.17, 0.07)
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
		_belly(skin.limb(path[i], path[i + 1], a, b, index, _spec.skin), Vector3.DOWN, 0.55)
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
		_belly(skin.limb(rise[i], rise[i + 1], 0.205 - i * 0.004, 0.201 - i * 0.004, bone("spine_%02d" % (4 - i)), _spec.skin), Vector3(0, 0, 1), 0.45)
	parent = "spine_04"
	for i: int in coil.size() - 1:
		var title: String = "spine_%02d" % (5 + i)
		var index: int = _bone(title, parent, coil[i])
		_belly(skin.limb(coil[i], coil[i + 1], lerpf(0.19, 0.05, i / 10.0), lerpf(0.19, 0.05, (i + 1) / 10.0), index, _spec.skin), Vector3.DOWN, 0.3)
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
	_belly(skin.ball(Vector3(0, 0.55, -0.06), Vector3(0.34, 0.31, 0.36) * g, pelvis, _spec.skin), Vector3(0, -0.35, 1), 0.2)
	_belly(skin.ball(Vector3(0, 0.76, 0.04), Vector3(0.31, 0.32, 0.30) * g, chest, _spec.skin), Vector3(0, -0.1, 1), 0.2)
	_belly(skin.limb(Vector3(0, 0.90, 0.08), Vector3(0, 1.12, 0.16), 0.22, 0.20, neck, _spec.skin), Vector3(0, 0, 1), 0.4)
	var shank: Color = _spec.horn_color.lerp(Color("e8a24a"), 0.55) if _spec.beak else _spec.skin.darkened(0.12)
	for side: float in [1.0, -1.0]:
		var tag: String = "l" if side > 0 else "r"
		var hip: Vector3 = Vector3(side * 0.17 * g, 0.40, -0.02)
		var knee: Vector3 = Vector3(side * 0.18 * g, 0.24, 0.02)
		var foot: Vector3 = Vector3(side * 0.18 * g, 0.05, 0.0)
		var thigh: int = _bone("leg_%s_thigh" % tag, "pelvis", hip)
		var shin: int = _bone("leg_%s_shin" % tag, "leg_%s_thigh" % tag, knee)
		skin.limb(hip, knee, 0.15 * _spec.leg, 0.095, thigh, _spec.skin)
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

func head_size() -> float:
	return _head.basis.x.length()


func head_turn() -> Basis:
	return _head.basis.orthonormalized()


## Điểm trên da khi nhìn từ [param center] ra hướng [param out].
func on_skin(center: Vector3, out: Vector3) -> Vector3:
	return skin.surface(center + out.normalized() * 0.9, out.normalized())


func on_head(x: float, y: float, z: float) -> Vector3:
	return _head * Vector3(x, y, z)


func _head_skin() -> void:
	var size: float = _head.basis.x.length()
	var turn: Basis = _head.basis.orthonormalized()
	var skull: int = bone("head")
	skin.ball(on_head(0, 0.02, 0), Vector3(0.40, 0.35, 0.36) * size, skull, _spec.skin, turn)
	for side: float in [-1.0, 1.0]:
		skin.ball(on_head(side * 0.19, -0.11, 0.12), Vector3(0.20, 0.17, 0.20) * size, skull, _spec.skin, turn)
		if _spec.blush:
			skin.stain(on_head(side * 0.33, -0.09, 0.27), 0.13 * size, BLUSH)
	if not _spec.beak:
		_belly(skin.ball(on_head(0, -0.12, 0.30), Vector3(0.235, 0.155, 0.19) * size, skull, _spec.skin.lightened(0.07), turn), turn * Vector3(0, -1, 0.25), 0.4)


func _face() -> void:
	var eyes: int = _bone("eyes", "head", on_head(0, 0.09, 0.0))
	var lids: int = _bone("lids", "head", on_head(0, 0.09, 0.0))
	var size: float = _head.basis.x.length()
	for side: float in [-1.0, 1.0]:
		var out: Vector3 = (_head.basis * Vector3(side * 0.34, 0.24, 1)).normalized()
		var spot: Vector3 = skin.surface(on_head(side * 0.185, 0.085, 0.0) + out * 0.7, out)
		var look: Basis = facing(out)
		builder.bone = lids
		var lash: PackedVector3Array = []
		for i: int in 4:
			var bow: float = i / 1.5 - 1.0
			var at: Vector3 = spot + (look.x * bow * 0.095 + look.y * (bow * bow * 0.045 - 0.05)) * size
			lash.append(skin.surface(at + out * 0.3, out) + out * 0.012)
		builder.tube(lash, [0.004, 0.016, 0.016, 0.004], PUPIL, PUPIL, 3)
		builder.bone = eyes
		builder.dome(WHITE, spot - out * 0.03 * size, Vector3(0.125, 0.150, 0.062) * size, look, 14, 3)
		builder.zone = 0.25
		builder.dome(_spec.eye, spot + out * 0.010 * size - look.x * side * 0.014, Vector3(0.096, 0.122, 0.036) * size, look, 12)
		builder.zone = 0.0
		builder.dome(PUPIL, spot + out * 0.018 * size - look.x * side * 0.016, Vector3(0.072, 0.096, 0.036) * size, look, 12)
		builder.dome(Color.WHITE, spot + out * 0.046 * size - look.x * 0.028 + look.y * 0.045, Vector3(0.034, 0.038, 0.014) * size, look, 7, 1)
		builder.dome(Color.WHITE, spot + out * 0.046 * size + look.x * 0.022 - look.y * 0.034, Vector3(0.016, 0.018, 0.010) * size, look, 6, 1)
		if _spec.brow > 0.0:
			_eyelid(spot - out * 0.03 * size, look, side, size)
	builder.bone = bone("head")
	if _spec.beak:
		var beak: Color = _spec.horn_color.lerp(Color("f0a43c"), 0.5)
		builder.tube([on_head(0, -0.04, 0.27), on_head(0, -0.055, 0.40), on_head(0, -0.13, 0.50)], [0.115 * size, 0.085 * size, 0.0], beak, beak.darkened(0.08), 8, 0.8)
		return
	var front: Vector3 = _head.basis.orthonormalized() * Vector3(0, -0.28, 1).normalized()
	var lip: Vector3 = skin.surface(on_head(0, -0.165, 0.2) + front * 0.6, front)
	var smile: PackedVector3Array = []
	for i: int in 7:
		var bow: float = i / 3.0 - 1.0
		var way: Vector3 = (front + _head.basis.x.normalized() * bow * 0.75 + Vector3(0, bow * bow * 0.12, 0)).normalized()
		smile.append(skin.surface(lip - front * 0.12 + way * 0.5, way) + way * 0.004)
	builder.tube(smile, [0.004, 0.012, 0.014, 0.014, 0.014, 0.012, 0.004], MOUTH, MOUTH, 4)
	for side: float in [-1.0, 1.0]:
		var nose: Vector3 = (_head.basis * Vector3(side * 0.3, 0.55, 1)).normalized()
		builder.dome(_spec.skin.darkened(0.45), skin.surface(on_head(side * 0.075, -0.07, 0.3) + nose * 0.5, nose), Vector3(0.024, 0.017, 0.010) * size, facing(nose), 6, 1)


## Mí trên ôm sát tròng trắng. Mép dưới xếch thì tự tin, nằm ngang thì điềm đạm.
func _eyelid(center: Vector3, look: Basis, side: float, size: float) -> void:
	const COLUMNS: int = 8
	const ROWS: int = 3
	builder.zone = 1.0
	var before: PackedInt32Array = []
	for i: int in COLUMNS + 1:
		var x: float = lerpf(-0.99, 0.99, float(i) / COLUMNS)
		var top: float = sqrt(1.0 - x * x)
		var edge: float = clampf(1.0 - 2.0 * _spec.brow + x * side * _spec.slant * 0.7 - x * x * 0.15, -top, top)
		var row: PackedInt32Array = []
		for k: int in ROWS + 1:
			var y: float = lerpf(top, edge, float(k) / ROWS)
			var place: Vector3 = Vector3(x * 0.131, y * 0.157, sqrt(maxf(1.0 - x * x - y * y, 0.0)) * 0.082 + 0.004)
			row.append(builder.add_vertex(center + look * place * size, look * (place / Vector3(0.017, 0.025, 0.007)).normalized(), _spec.skin.darkened(0.05 if k < ROWS else 0.30)))
		if not before.is_empty():
			for k: int in ROWS:
				builder.add_face(before[k], row[k + 1], row[k])
				builder.add_face(before[k], before[k + 1], row[k + 1])
		before = row
	builder.zone = 0.0


## Hệ trục có Z hướng ra ngoài, Y gần thẳng đứng.
static func facing(out: Vector3) -> Basis:
	var x: Vector3 = Vector3.UP.cross(out).normalized()
	return Basis(x, out.cross(x), out)


## Quạt vây: các tia cứng nối bằng màng.
func fan(hub: Vector3, rays: Array[Vector3], lengths: PackedFloat32Array, web: Color, ray_color: Color, face: Vector3) -> void:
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
		var root: Vector3 = skin.surface(place + up * (_spine_radius[nearest] + 0.12), up) - up * 0.02
		var size: float = lerpf(1.0, 0.5, float(i) / (count - 1)) * (0.8 if serpent else 1.0)
		var side: Vector3 = ahead.cross(up)
		match _spec.back:
			Specs.Back.LEAVES:
				builder.blade(_spec.accent.darkened(0.12), _spec.accent.lightened(0.12), root, up * 0.9 + ahead, up - ahead * 0.5, 0.30 * size, 0.12 * size)
			Specs.Back.FRONDS:
				# Chồi dương xỉ cuộn tròn.
				if i < 6:
					var path: PackedVector3Array = [root - up * 0.03]
					var radii: PackedFloat32Array = [0.034 * size]
					for k: int in 7:
						var turn: float = PI + k * 0.85
						var reach: float = (0.095 - k * 0.010) * size
						path.append(root + up * 0.17 * size + ahead * 0.095 * size - ahead * -cos(turn) * reach - up * sin(turn) * reach * -1.0)
						radii.append((0.032 - k * 0.002) * size)
					builder.tube(path, radii, _spec.accent.darkened(0.12), _spec.accent.lightened(0.15), 5)
			Specs.Back.SPIKES:
				builder.blade(_spec.accent.darkened(0.08), _spec.accent.lightened(0.2), root, up + ahead * 0.55, side, 0.22 * size, 0.095 * size, [Vector2(0, 1.0), Vector2(0.45, 0.62), Vector2(1, 0)], 0.42)
			Specs.Back.COBBLES:
				if i < 6 and i > 0:
					builder.ellipsoid(_spec.accent, root + up * 0.01, Vector3(0.19, 0.12, 0.15) * size, Basis.IDENTITY, 8, 5, 0.03, i * 3 + 5)
					if i < 5:
						for flank: float in [-1.0, 1.0]:
							var out: Vector3 = (up + side * flank * 1.15).normalized()
							builder.ellipsoid(_spec.accent.lerp(_spec.belly, 0.35 if i % 2 == 0 else 0.0), on_skin(place, out), Vector3(0.14, 0.10, 0.13), Basis.IDENTITY, 8, 4, 0.03, i * 7 + 11)
			Specs.Back.STRATA:
				# Các tầng cát xếp chồng, thu nhỏ dần lên trên.
				if i == 2:
					for layer: int in 5:
						var wide: float = 1.0 - layer * 0.13
						builder.ellipsoid(_spec.skin.darkened(0.12) if layer % 2 == 0 else _spec.belly, Vector3(0, 0.78 + layer * 0.058, -0.16), Vector3(0.40 * wide, 0.075, 0.56 * wide), Basis.from_euler(Vector3(-0.10, 0, 0)), 16, 4)
			Specs.Back.FIN:
				builder.blade(_spec.wing.lerp(_spec.accent, 0.5), _spec.wing.lightened(0.2), root, up + ahead * 0.9, side, 0.25 * size, 0.095 * size, [Vector2(0, 1.0), Vector2(0.4, 0.85), Vector2(0.75, 0.5), Vector2(1, 0)], 0.16)
	if _spec.back == Specs.Back.RIBBON:
		_ribbon(along)


## Vây lưng liền mảnh gợn sóng từ gáy tới đuôi.
func _ribbon(along: Curve3D) -> void:
	var total: float = along.get_baked_length()
	const STEPS: int = 34
	for face: float in [1.0, -1.0]:
		var before: PackedInt32Array = []
		for i: int in STEPS + 1:
			var t: float = float(i) / STEPS
			var offset: float = total * lerpf(0.02, 0.97, t)
			var place: Vector3 = along.sample_baked(offset)
			var ahead: Vector3 = (along.sample_baked(minf(offset + 0.05, total)) - along.sample_baked(maxf(offset - 0.05, 0))).normalized()
			var up: Vector3 = Vector3(0, 0, -1).lerp(Vector3.UP, smoothstep(0.20, 0.32, t))
			up = (up - ahead * up.dot(ahead)).normalized()
			var nearest: int = 0
			for k: int in _spine.size():
				if _spine[k].distance_to(place) < _spine[nearest].distance_to(place):
					nearest = k
			builder.bone = _spine_bones[nearest]
			var root: Vector3 = skin.surface(place + up * (_spine_radius[nearest] + 0.12), up) - up * 0.02
			var side: Vector3 = ahead.cross(up)
			var high: float = (0.17 + 0.05 * sin(i * 1.3)) * lerpf(1.0, 0.6, t) * smoothstep(0.0, 0.06, t)
			var row: PackedInt32Array = [builder.add_vertex(root, side * face, _spec.accent.darkened(0.08)), builder.add_vertex(root + up * high + side * sin(i * 1.3) * 0.035, side * face, _spec.belly)]
			if not before.is_empty():
				builder.add_face(before[0], before[1], row[1])
				builder.add_face(before[0], row[1], row[0])
			before = row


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
			builder.blade(a.darkened(0.15), a.lightened(0.1), end - along * 0.04, along, face, 0.62, 0.24, [Vector2(0, 0.12), Vector2(0.25, 0.85), Vector2(0.45, 1.0), Vector2(0.75, 0.55), Vector2(1, 0)])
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
				builder.dome(Color("fff1e4"), end + along * 0.06 + out * 0.155, Vector3(0.038, 0.038, 0.012), facing(out), 7, 1)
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
			var long: float = 0.46 if _spec.tail == Specs.Tail.FAN else 0.78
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
			fan(end - along * 0.06, [along * 0.55 + side, along + side * 0.5, along, along - side * 0.5, along * 0.55 - side], PackedFloat32Array([0.30, 0.40, 0.34, 0.40, 0.30]), _spec.wing, _spec.skin, face)
		Specs.Tail.TWIN_FIN:
			fan(end - along * 0.05, [along * 0.8 + side, along * 1.6 + side, along * 3 + side], PackedFloat32Array([0.36, 0.46, 0.26]), _spec.wing, _spec.skin, face)
			fan(end - along * 0.05, [along * 0.8 - side, along * 1.6 - side, along * 3 - side], PackedFloat32Array([0.36, 0.46, 0.26]), _spec.wing, _spec.skin, face)
		Specs.Tail.CURL:
			var path: PackedVector3Array = []
			var radii: PackedFloat32Array = []
			for i: int in 10:
				var turn: float = -PI / 2 + i * 0.62
				var reach: float = 0.17 - i * 0.012
				path.append(end + along * (0.17 + sin(turn) * reach) + side * cos(turn) * reach)
				radii.append(0.05 - i * 0.004)
			builder.tube(path, radii, _spec.skin, a, 6)
		Specs.Tail.RIBBON:
			# Dải lụa mở rộng, đầu xẻ hai.
			for flank: float in [-1.0, 1.0]:
				builder.blade(a, _spec.belly, end - along * 0.05, along + side * flank * 0.32, face, 0.62, 0.13, [Vector2(0, 0.3), Vector2(0.3, 0.6), Vector2(0.7, 1.0), Vector2(1, 0.1)], 0.08, 0.35)
		Specs.Tail.SPEAR:
			for flat: Vector3 in [face, side]:
				builder.blade(a, _spec.belly, end - along * 0.05, along, flat, 0.50, 0.13, [Vector2(0, 0.35), Vector2(0.25, 0.4), Vector2(0.38, 1.0), Vector2(1, 0)], 0.3)
		Specs.Tail.PUFF:
			builder.ellipsoid(_spec.belly, end + along * 0.08, Vector3.ONE * 0.21, Basis.IDENTITY, 10, 6, 0.03, 4)
			for i: int in 5:
				var out: Vector3 = (side * cos(i * 1.26) + face * sin(i * 1.26) + along * 0.7).normalized()
				builder.ellipsoid(_spec.belly.lerp(_spec.wing, 0.35), end + along * 0.08 + out * 0.14, Vector3.ONE * 0.105, Basis.IDENTITY, 7, 4)
		Specs.Tail.SWALLOW:
			for flank: float in [-1.0, 1.0]:
				builder.blade(_spec.skin, a, end - along * 0.05, along + Vector3.RIGHT * flank * 0.42, Vector3.UP, 0.80, 0.11, [Vector2(0, 0.5), Vector2(0.35, 1.0), Vector2(0.7, 0.55), Vector2(1, 0)], 0.12, 0.12)
			builder.blade(_spec.skin, _spec.skin.lightened(0.15), end - along * 0.05, along, Vector3.UP, 0.34, 0.10)
		Specs.Tail.PEACOCK:
			# Đuôi quạt dựng tròn kiểu công trống.
			for i: int in 9:
				var turn: float = (i - 4) * 0.33
				var way: Vector3 = Vector3(sin(turn), cos(turn), -0.45)
				builder.blade(_spec.horn_color.darkened(0.18), a, end - Vector3(0, 0.08, 0), way, Vector3(0, 0.4, 1), 0.86, 0.16, [Vector2(0, 0.2), Vector2(0.5, 0.65), Vector2(0.85, 1.0), Vector2(1, 0.35)])
				builder.dome(Color("c8622e"), end - Vector3(0, 0.08, 0) + way.normalized() * 0.71 + Vector3(0, 0.4, 1).normalized() * 0.03, Vector3(0.07, 0.085, 0.015), facing(Vector3(0, 0.4, 1).normalized()), 7, 1)
		Specs.Tail.VEIL:
			for i: int in 5:
				var turn: float = (i - 2) * 0.24
				builder.blade(_spec.skin, a.lightened(0.1), end - along * 0.06, Vector3(sin(turn), 0.10, -cos(turn)), Vector3.UP, 0.92 - absf(i - 2) * 0.12, 0.09, [Vector2(0, 0.4), Vector2(0.4, 0.9), Vector2(0.8, 0.6), Vector2(1, 0)], 0.1, -0.5)
		Specs.Tail.PADDLE:
			builder.ellipsoid(_spec.wing, end + along * 0.17, Vector3(0.20, 0.27, 0.05), Basis(side, along, side.cross(along)), 12, 6)
		Specs.Tail.ROUND_FIN:
			fan(end - along * 0.08, [side + along * 0.1, along * 0.6 + side, along + side * 0.35, along - side * 0.35, along * 0.6 - side, along * 0.1 - side], PackedFloat32Array([0.34, 0.42, 0.44, 0.44, 0.42, 0.34]), _spec.wing, _spec.skin, face)
		Specs.Tail.ICE_FIN:
			for i: int in 5:
				var turn: float = (i - 2) * 0.42
				builder.blade(_spec.skin.lightened(0.1), a.lightened(0.3), end - along * 0.05, along * cos(turn) + side * sin(turn), face, 0.46 - absf(i - 2) * 0.05, 0.08, [Vector2(0, 0.6), Vector2(0.6, 1.0), Vector2(1, 0)], 0.3)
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
		var tips: PackedVector3Array = [Vector3(1.18, 0.92, -0.40), Vector3(0.86, 0.70, -0.46), Vector3(0.52, 0.62, -0.42)]
		match _spec.wings:
			Specs.Wing.NARROW: tips = [Vector3(1.52, 1.06, -0.62), Vector3(0.98, 0.94, -0.52), Vector3(0.54, 0.80, -0.42)]
			Specs.Wing.CLOUD: tips = [Vector3(1.22, 1.04, -0.36), Vector3(0.98, 0.66, -0.44), Vector3(0.56, 0.54, -0.42)]
			Specs.Wing.GRACE: tips = [Vector3(1.40, 1.30, -0.46), Vector3(1.20, 0.80, -0.50), Vector3(0.62, 0.56, -0.44)]
			Specs.Wing.BAT: tips = [Vector3(1.02, 0.66, -0.44), Vector3(0.74, 0.44, -0.46), Vector3(0.46, 0.46, -0.42)]
		for i: int in 3:
			tips[i].x *= side
		var inner: Vector3 = Vector3(side * 0.20, 0.60, -0.28)
		builder.membrane(_spec.wing, _spec.wing.darkened(0.05), elbow, [root, inner, (inner + tips[2]) / 2 + Vector3(0, 0.07, 0.02), tips[2]], face)
		builder.bone = fore
		builder.zone = 1.0
		builder.tube([elbow, wrist], [0.050, 0.036], arm, arm, 7)
		builder.zone = 0.0
		builder.tube([wrist, wrist + Vector3(side * 0.03, 0.12, 0.03)], [0.030, 0.0], CLAW, CLAW, 5)
		builder.membrane(_spec.wing, _spec.wing.lightened(0.10), wrist, _wing_rim(tips) + PackedVector3Array([elbow]), face)
		for tip: Vector3 in tips:
			builder.zone = 1.0
			builder.tube([wrist if tip != tips[2] else elbow, tip], [0.026, 0.008], arm, arm, 5)
			builder.zone = 0.0


## Mép cánh giữa ba đầu xương: răng cưa, phồng như mây, hay lõm trơn.
func _wing_rim(tips: PackedVector3Array) -> PackedVector3Array:
	var rim: PackedVector3Array = [tips[0]]
	for i: int in 2:
		var a: Vector3 = tips[i]
		var b: Vector3 = tips[i + 1]
		match _spec.wings:
			Specs.Wing.RAGGED:
				rim.append_array([a.lerp(b, 0.28) + Vector3(0, 0.13, 0), a.lerp(b, 0.42) + Vector3(0, -0.03, 0), a.lerp(b, 0.66) + Vector3(0, 0.13, 0)])
			Specs.Wing.CLOUD:
				for k: int in 5:
					var t: float = (k + 1) / 6.0
					rim.append(a.lerp(b, t) + (Vector3(a.x + b.x, 0, 0).normalized() * 0.6 + Vector3.DOWN) * sin(t * PI) * 0.13)
			Specs.Wing.NARROW:
				rim.append(a.lerp(b, 0.6) + Vector3(0, 0.05, 0))
			Specs.Wing.BAT:
				rim.append_array([a.lerp(b, 0.3) + Vector3(0, 0.14, 0), a.lerp(b, 0.7) + Vector3(0, 0.14, 0)])
			_:
				rim.append_array([a.lerp(b, 0.25) + Vector3(0, 0.07, 0), a.lerp(b, 0.6) + Vector3(0, 0.09, 0)])
		rim.append(b)
	return rim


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
				var droop: bool = _spec.wings == Specs.Wing.DROOP
				var fall: Vector3 = Vector3(side * lerpf(0.10, 0.5 if droop else 1.1, t * t), -1.0 + (0.1 if droop else 0.55) * t * t, -0.25)
				var tone: Color = _spec.wing if row == 0 else _spec.skin
				builder.zone = float(row)
				builder.blade(tone.lerp(_spec.skin, 0.35 if row == 0 else 0.0), tone, place - Vector3(0, 0.02, 0.02 * (1 - row)) + face * 0.022 * row, fall, face, ((0.74 if droop else 0.46) if row == 0 else 0.25) * lerpf(0.8, 1.05, t), 0.082 if row == 0 else 0.075,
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
			skin.stain(spot * 1.12, 0.13, Color(_spec.mark_color, 0.75))
	if _spec.mark == Specs.Mark.RINGS:
		for i: int in range(3, _spine.size()):
			skin.stain(_spine[i] + Vector3(0, _spine_radius[i], 0), 0.15, Color(_spec.mark_color, 0.8))


func _marks() -> void:
	builder.bone = bone("head")
	match _spec.mark:
		Specs.Mark.SPOTS:
			for spot: Vector3 in [Vector3(-0.10, 0.9, 0.62), Vector3(0.11, 0.95, 0.55), Vector3(0.0, 0.72, 0.85), Vector3(-0.24, 1, 0.35), Vector3(0.25, 1, 0.32)]:
				dot(on_head(0, 0, 0), _head.basis * spot, 0.036 - 0.006 * absf(spot.x), _spec.mark_color)
			if _spec.rig != Specs.Rig.FEATHERED:
				for spot: Vector3 in [Vector3(0.8, 0.8, -0.1), Vector3(-0.8, 0.8, -0.1), Vector3(0.95, 0.45, 0.2), Vector3(-0.95, 0.45, 0.2)]:
					builder.bone = bone("chest")
					dot(Vector3(0, 0.56, -0.02), spot, 0.05, _spec.mark_color)
					builder.bone = bone("pelvis")
					dot(Vector3(0, 0.54, -0.36), spot, 0.043, _spec.mark_color)
		Specs.Mark.BOLT:
			for side: float in [-1.0, 1.0]:
				var out: Vector3 = (_head.basis * Vector3(side * 0.36, 0.92, 0.55)).normalized()
				builder.at = Transform3D(facing(out), skin.surface(on_head(0, 0, 0) + out * 0.8, out))
				builder.slab(_spec.mark_color, PackedVector2Array([Vector2(0.02, 0.11), Vector2(-0.05, 0.0), Vector2(0.0, 0.0), Vector2(-0.03, -0.11), Vector2(0.06, 0.03), Vector2(0.01, 0.03)]), 0.03, Vector3.ZERO)
				builder.at = Transform3D.IDENTITY
		Specs.Mark.LAVA:
			for spot: Vector3 in [Vector3(-0.28, 0.9, 0.6), Vector3(0.28, 0.9, 0.6), Vector3(0.0, 0.8, 0.85)]:
				dot(on_head(0, 0, 0), _head.basis * spot, 0.034, _spec.mark_color)
		Specs.Mark.STARS:
			# Đốm sao dọc sống lưng, to nhỏ xen kẽ.
			for i: int in range(1, _spine.size() - 1):
				builder.bone = _spine_bones[i]
				var up: Vector3 = Vector3(0, 0, -1) if i < 3 else Vector3.UP
				dot(_spine[i], up + Vector3(0.35 if i % 2 == 0 else -0.35, 0, 0), 0.05 if i % 2 == 0 else 0.032, _spec.mark_color)
				dot(_spine[i].lerp(_spine[i + 1], 0.5), up + Vector3(-0.45 if i % 2 == 0 else 0.5, 0, 0), 0.026, _spec.mark_color)
			builder.bone = bone("head")
			for spot: Vector3 in [Vector3(-0.22, 1, 0.5), Vector3(0.2, 1, 0.42), Vector3(0.0, 0.8, 0.72)]:
				dot(on_head(0, 0, 0), _head.basis * spot, 0.034, _spec.mark_color)
		Specs.Mark.GLOW:
			for side: float in [-1.0, 1.0]:
				for i: int in 5:
					builder.bone = bone("chest" if i < 3 else "pelvis")
					dot(Vector3(0, 0.55, 0.12 - i * 0.14), Vector3(side, 0.18 + 0.12 * (i % 2), 0), 0.044 - i * 0.004, _spec.mark_color)
				builder.bone = bone("head")
				dot(on_head(0, 0, 0), _head.basis * Vector3(side * 0.9, -0.1, 0.35), 0.034, _spec.mark_color)


func dot(center: Vector3, direction: Vector3, radius: float, color: Color) -> void:
	var out: Vector3 = direction.normalized()
	var place: Vector3 = skin.surface(center + out * 0.8, out)
	builder.dome(color, place, Vector3(radius, radius, 0.014), facing(skin.normal_at(place)), 9, 1)
