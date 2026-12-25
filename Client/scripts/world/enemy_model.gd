class_name EnemyModel
extends Node3D
## Kẻ địch dựng tạm bằng khối (theo AN08 §B): mỗi họ một dáng, màu theo nguyên tố. Mặt nhìn về +Z, chân ở y = 0.

const DARK: Color = Color("4a4458")
const GLINT: Color = Color("fff4d6")
const GOLD: Color = Color("d99a3a")
const EYE: Color = Color("2b1d12")

var height: float = 1.4
var _main: Color
var _soft: Color
var _boss: bool
var _breath: Tween


func _init(enemy: PveCatalog.Enemy) -> void:
	_boss = enemy.boss
	# Thân ngả màu đất để hợp cảnh; nguyên tố vẫn đọc được từ xa.
	_main = Palette.ELEMENTS[enemy.element].lerp(Palette.WOOD, 0.18)
	if enemy.element == "dark":
		_main = _main.lightened(0.22)
	_soft = _main.lightened(0.35)
	match enemy.id:
		"ENM_001", "ENM_004", "ENM_008", "ENM_012", "ENM_021": _beetle(enemy.id)
		"ENM_002": _wolf()
		"ENM_003": _flyer(true)
		"ENM_006", "ENM_014": _flyer(false)
		"ENM_007", "ENM_013", "ENM_017", "ENM_019", "ENM_022", "ENM_025": _golem(enemy.id in ["ENM_013", "ENM_019", "ENM_025"])
		"ENM_010", "ENM_015", "ENM_016": _spirit()
		"ENM_005": _snake()
		_: _lizard()
	_merge()
	var size: float = 1.75 if _boss else 1.35
	scale = Vector3.ONE * size
	height *= size


## Gộp các khối thành một lưới, mỗi màu một mặt, để mỗi kẻ địch chỉ tốn vài lượt vẽ.
func _merge() -> void:
	var tools: Dictionary[Material, SurfaceTool] = {}
	for part: Node in get_children():
		var block: MeshInstance3D = part as MeshInstance3D
		if not tools.has(block.material_override):
			tools[block.material_override] = SurfaceTool.new()
			tools[block.material_override].begin(Mesh.PRIMITIVE_TRIANGLES)
		tools[block.material_override].append_from(block.mesh, 0, block.transform)
		block.free()
	var mesh: ArrayMesh = ArrayMesh.new()
	for material: Material in tools:
		tools[material].set_material(material)
		tools[material].commit(mesh)
	var body: MeshInstance3D = MeshInstance3D.new()
	body.name = "Body"
	body.mesh = mesh
	add_child(body)


func _ready() -> void:
	Settings.changed.connect(_breathe)
	_breathe()


## Khối dựng không có xương, nên nhịp thở là co giãn nhẹ cả thân.
func _breathe() -> void:
	if _breath != null:
		_breath.kill()
		scale.y = scale.x
	if Settings.reduced_motion:
		return
	_breath = create_tween().set_loops()
	var beat: float = 0.9 if _boss else 0.7
	_breath.tween_property(self, "scale:y", scale.x * 1.035, beat).set_trans(Tween.TRANS_SINE)
	_breath.tween_property(self, "scale:y", scale.x, beat).set_trans(Tween.TRANS_SINE)


func play(clip: StringName) -> void:
	if clip != &"defeat":
		return
	if _breath != null:
		_breath.kill()
	if Settings.changed.is_connected(_breathe):
		Settings.changed.disconnect(_breathe)
	if Settings.reduced_motion or not is_inside_tree():
		hide()
		return
	var fall: Tween = create_tween().set_parallel()
	fall.tween_property(self, "rotation_degrees:z", 75.0, 0.35).set_ease(Tween.EASE_IN).set_trans(Tween.TRANS_QUAD)
	fall.tween_property(self, "scale", Vector3.ONE * 0.01, 0.35).set_delay(0.35)
	fall.chain().tween_callback(hide)


func _beetle(id: String) -> void:
	var crab: bool = id == "ENM_004"
	var spider: bool = id == "ENM_008"
	height = 1.35 if _boss else 1.05
	_ball(DARK, Vector3(0.46, 0.32, 0.51), Vector3(0, 0.48, 0))
	_ball(_main, Vector3(0.44, 0.29, 0.32), Vector3(0, 0.6, 0.18))
	_ball(DARK, Vector3(0.31, 0.25, 0.29), Vector3(0, 0.48, 0.44))
	_ball(_main, Vector3(0.33, 0.16, 0.28), Vector3(0, 0.61, 0.445))
	_eyes(0.175, 0.49, 0.66)
	for side: float in [-1.0, 1.0]:
		_ball(_main, Vector3(0.29, 0.31, 0.51), Vector3(side * 0.2, 0.62, -0.35), Vector3(0, 0, side * -12))
		_ball(GOLD if _boss else GLINT, Vector3(0.09, 0.06, 0.13), Vector3(side * 0.3, 0.88, -0.38))
		var legs: int = 4 if spider or crab else 3
		for i: int in legs:
			var z: float = 0.32 - 0.65 * i / (legs - 1)
			var knee: Vector3 = Vector3(side * (0.77 if spider else 0.57), 0.58 if spider else 0.41, z * 1.42)
			_limb(DARK, Vector3(side * 0.28, 0.33, z), knee, 0.08, 0.065)
			_limb(DARK, knee, Vector3(knee.x + side * 0.1, 0.02, z * 1.84), 0.075, 0.02)
		var claw: Vector3 = Vector3(side * 0.35, 0.39, 0.66)
		_limb(DARK, Vector3(side * 0.22, 0.39, 0.49), claw, 0.09, 0.08)
		_spike(_main if crab else GLINT, claw, 0.16 if crab else 0.09, 0.3, Vector3(-side * 0.55, 0.24, 1))
		if _boss:
			_spike(GOLD, Vector3(side * 0.28, 0.75, 0.19), 0.1, 0.38, Vector3(side * 0.5, 1, -0.4))
			_spike(GOLD, Vector3(0, 0.96, 0.76), 0.08, 0.26, Vector3(side * 0.9, 1, 0))
		elif not crab:
			_limb(GLINT, Vector3(side * 0.15, 0.7, 0.44), Vector3(side * 0.33, 0.95, 0.6), 0.032, 0.015)
	if _boss:
		_limb(GOLD, Vector3(0, 0.64, 0.61), Vector3(0, 0.97, 0.76), 0.11, 0.07)


func _wolf() -> void:
	height = 1.4
	_ball(DARK, Vector3(0.29, 0.25, 0.59), Vector3(0, 0.56, 0))
	_ball(_main, Vector3(0.39, 0.39, 0.36), Vector3(0, 0.7, 0.26))
	_ball(_main, Vector3(0.29, 0.27, 0.29), Vector3(0, 0.86, 0.49))
	_limb(GLINT, Vector3(0, 0.82, 0.58), Vector3(0, 0.776, 0.916), 0.16, 0.085)
	_ball(EYE, Vector3(0.09, 0.06, 0.065), Vector3(0, 0.8, 0.9))
	_eyes(0.164, 0.884, 0.706)
	for side: float in [-1.0, 1.0]:
		_spike(DARK, Vector3(side * 0.164, 1.02, 0.49), 0.14, 0.36, Vector3(side * 0.35, 1, -0.32))
		_spike(_soft, Vector3(side * 0.164, 1.06, 0.55), 0.075, 0.22, Vector3(side * 0.35, 1, -0.28))
		for i: int in 3:
			_spike(_main if i == 1 else _soft, Vector3(side * 0.2, 0.92 - 0.13 * i, 0.25), 0.15, 0.39, Vector3(side * 0.46, 0.3 - 0.27 * i, -1))
		for front: float in [-1.0, 1.0]:
			var knee: Vector3 = Vector3(side * 0.19, 0.27, 0.33 * front - 0.06)
			_limb(DARK, Vector3(side * 0.18, 0.57, 0.32 * front), knee, 0.14, 0.08)
			_limb(DARK, knee, Vector3(side * 0.19, 0.07, 0.33 * front), 0.075, 0.056)
			_ball(GLINT, Vector3(0.09, 0.065, 0.13), Vector3(side * 0.19, 0.065, 0.33 * front + 0.04))
	_limb(_main, Vector3(0, 0.61, -0.41), Vector3(0, 0.83, -0.8), 0.11, 0.19)
	_spike(_soft, Vector3(0, 0.83, -0.8), 0.19, 0.38, Vector3(0, 1, -0.58))


## Dơi (tai to, cánh màng) hoặc chim (mỏ, cánh lông).
func _flyer(bat: bool) -> void:
	height = 1.55
	_ball(DARK if bat else _main, Vector3(0.29, 0.36, 0.33), Vector3(0, 0.78, 0))
	_ball(_soft, Vector3(0.2, 0.25, 0.2), Vector3(0, 0.72, 0.15))
	_ball(DARK if bat else _main, Vector3(0.32, 0.27, 0.27), Vector3(0, 1.12, 0.16))
	if bat:
		_eyes(0.15, 1.14, 0.38)
	else:
		for side: float in [-1.0, 1.0]:
			_ball(GLINT, Vector3(0.14, 0.14, 0.06), Vector3(side * 0.14, 1.16, 0.36))
			_ball(EYE, Vector3(0.08, 0.08, 0.05), Vector3(side * 0.14, 1.16, 0.41))
		_spike(GOLD, Vector3(0, 1.07, 0.38), 0.1, 0.24, Vector3(0, -0.27, 1))
	for side: float in [-1.0, 1.0]:
		_spike(_main, Vector3(side * 0.18, 1.28, 0.14), 0.16 if bat else 0.09, 0.45 if bat else 0.26, Vector3(side * 0.55, 1, -0.2))
		_limb(DARK, Vector3(side * 0.21, 0.95, 0), Vector3(side * 0.72, 1.3, 0.06), 0.07, 0.05)
		for i: int in 3:
			var tip: Vector3 = Vector3(side * (0.62 + 0.28 * i), 0.66 + 0.2 * i, -0.2)
			var root: Vector3 = Vector3(side * (0.3 + 0.2 * i), 1.02 + 0.12 * i, 0.02)
			var feather: MeshInstance3D = _limb(_main if i % 2 == 0 else _soft, root, tip, 0.19, 0.05)
			feather.scale.z = 0.3
		_limb(GOLD, Vector3(side * 0.12, 0.5, 0.02), Vector3(side * 0.12, 0.05, 0.08), 0.04, 0.03)
		_ball(GOLD, Vector3(0.08, 0.04, 0.12), Vector3(side * 0.12, 0.04, 0.12))
	_spike(_main, Vector3(0, 0.66, -0.25), 0.15, 0.42, Vector3(0, -0.5, -1))


func _golem(guardian: bool) -> void:
	height = 1.55
	var trim: Color = GOLD if _boss or guardian else _soft
	_limb(_main, Vector3(0, 0.39, 0), Vector3(0, 1.0, 0), 0.28, 0.46)
	_ball(trim, Vector3(0.19, 0.2, 0.09), Vector3(0, 0.79, 0.4))
	_box(DARK, Vector3(0.45, 0.31, 0.38), Vector3(0, 1.11, 0.05))
	_box(_main, Vector3(0.56, 0.14, 0.47), Vector3(0, 1.28, 0.05))
	for side: float in [-1.0, 1.0]:
		_ball(GLINT, Vector3(0.055, 0.05, 0.03), Vector3(side * 0.11, 1.12, 0.25))
		_box(DARK, Vector3(0.26, 0.45, 0.27), Vector3(side * 0.19, 0.27, 0))
		_box(_main, Vector3(0.34, 0.18, 0.48), Vector3(side * 0.19, 0.09, 0.035))
		var shoulder: Vector3 = Vector3(side * 0.42, 0.9, 0)
		_limb(DARK, shoulder, shoulder + Vector3(side * 0.19, -0.4, 0.1), 0.14, 0.11)
		_ball(_main, Vector3(0.27, 0.22, 0.28), shoulder + Vector3(side * 0.09, 0, 0))
		_box(_main, Vector3(0.35, 0.36, 0.41), shoulder + Vector3(side * 0.19, -0.47, 0.12))
		_box(trim, Vector3(0.37, 0.08, 0.43), shoulder + Vector3(side * 0.19, -0.35, 0.12))
		if guardian or _boss:
			_spike(trim, Vector3(side * 0.19, 1.32, 0.05), 0.1, 0.26, Vector3(side * 0.6, 1, 0))
			_spike(trim, shoulder + Vector3(side * 0.13, 0.16, 0), 0.13, 0.32, Vector3(side * 0.4, 1, 0))


func _spirit() -> void:
	height = 1.55
	_ball(_main, Vector3(0.3, 0.34, 0.29), Vector3(0, 0.72, 0))
	_ball(_main, Vector3(0.37, 0.35, 0.38), Vector3(0, 1.0, 0))
	_spike(_soft, Vector3(0, 1.22, -0.05), 0.24, 0.4, Vector3(0, 1, -0.7))
	_ball(DARK, Vector3(0.3, 0.21, 0.18), Vector3(0, 0.98, 0.23))
	for side: float in [-1.0, 1.0]:
		_ball(GLINT, Vector3(0.05, 0.085, 0.04), Vector3(side * 0.12, 1.0, 0.39))
		_ball(_soft, Vector3(0.12, 0.16, 0.13), Vector3(side * 0.48, 0.78, 0.05))
		_spike(_main, Vector3(side * 0.48, 0.78, 0), 0.1, 0.4, Vector3(side * 0.3, 0.17, -1))
	_limb(_main, Vector3(0, 0.55, 0), Vector3(0, 0.3, -0.14), 0.22, 0.13)
	_spike(_soft, Vector3(0, 0.3, -0.14), 0.13, 0.42, Vector3(0, -0.2, -1))


func _snake() -> void:
	height = 1.45
	for i: int in 9:
		var turn: float = i * 0.8
		var at: Vector3 = Vector3(sin(turn) * (0.5 - i * 0.035), 0.16 + i * 0.06, cos(turn) * (0.5 - i * 0.035) - 0.1)
		_ball(_main if i % 2 == 0 else _soft, Vector3.ONE * (0.15 + i * 0.012), at)
		_spike(GOLD, at + Vector3(0, 0.12, 0), 0.05, 0.16, Vector3(sin(turn), 1.4, cos(turn)))
	_limb(_main, Vector3(0, 0.6, -0.1), Vector3(0, 1.1, 0.16), 0.23, 0.18)
	_head(1.18, 0.26)


func _lizard() -> void:
	height = 1.3
	_ball(_main, Vector3(0.36, 0.3, 0.55), Vector3(0, 0.46, -0.05))
	_ball(_soft, Vector3(0.28, 0.22, 0.45), Vector3(0, 0.38, 0.04))
	_limb(_main, Vector3(0, 0.55, 0.3), Vector3(0, 0.86, 0.45), 0.22, 0.2)
	_head(0.92, 0.5)
	for side: float in [-1.0, 1.0]:
		for front: float in [-0.32, 0.28]:
			_limb(_main, Vector3(side * 0.26, 0.4, front), Vector3(side * 0.42, 0.08, front + 0.06), 0.12, 0.09)
			_ball(_soft, Vector3(0.12, 0.07, 0.15), Vector3(side * 0.42, 0.07, front + 0.1))
	for i: int in 4:
		_spike(GOLD if _boss else DARK, Vector3(0, 0.74 - i * 0.05, 0.12 - i * 0.2), 0.09, 0.28, Vector3(0, 1, -0.6))
	_limb(_main, Vector3(0, 0.45, -0.5), Vector3(0.1, 0.3, -0.95), 0.2, 0.1)
	_spike(_main, Vector3(0.1, 0.3, -0.95), 0.1, 0.45, Vector3(0.5, 0.35, -1))


func _head(y: float, z: float) -> void:
	_ball(_main, Vector3(0.32, 0.28, 0.32), Vector3(0, y, z))
	_ball(_soft, Vector3(0.22, 0.14, 0.24), Vector3(0, y - 0.08, z + 0.22))
	_eyes(0.17, y + 0.06, z + 0.25)
	for side: float in [-1.0, 1.0]:
		_spike(GOLD if _boss else DARK, Vector3(side * 0.17, y + 0.2, z - 0.05), 0.08, 0.36 if _boss else 0.24, Vector3(side * 0.5, 1, -0.6))


func _eyes(x: float, y: float, z: float) -> void:
	for side: float in [-1.0, 1.0]:
		_ball(GLINT, Vector3(0.09, 0.1, 0.05), Vector3(side * x, y, z - 0.02))
		_ball(EYE, Vector3(0.055, 0.07, 0.04), Vector3(side * x, y, z + 0.02))


## [param radii] là bán trục.
func _ball(color: Color, radii: Vector3, at: Vector3, turn: Vector3 = Vector3.ZERO) -> void:
	MeshKit.ball(self, color, radii * 2.0, at, turn)


func _box(color: Color, size: Vector3, center: Vector3) -> void:
	MeshKit.box(self, color, size, center - Vector3(0, size.y / 2, 0))


func _spike(color: Color, from: Vector3, radius: float, length: float, way: Vector3) -> void:
	_limb(color, from, from + way.normalized() * length, radius, 0.0)


func _limb(color: Color, from: Vector3, to: Vector3, start: float, end: float) -> MeshInstance3D:
	var mesh: CylinderMesh = CylinderMesh.new()
	mesh.bottom_radius = start
	mesh.top_radius = end
	mesh.height = from.distance_to(to)
	mesh.radial_segments = 10
	mesh.rings = 1
	var node: MeshInstance3D = MeshKit.add(self, mesh, color, (from + to) / 2)
	node.quaternion = Quaternion(Vector3.UP, (to - from).normalized())
	return node
