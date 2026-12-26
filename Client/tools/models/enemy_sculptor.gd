extends RefCounted
## Nặn 25 kẻ địch PvE theo mười ảnh mẫu của chủ dự án (Art/Build/09_PvE_Enemies trên máy chủ dự án): mỗi họ một dáng,
## màu chính theo nguyên tố, mỗi loài thêm một nét riêng. Mặt nhìn về +Z, chân ở y = 0, đơn vị như enemy_model.gd.

const Builder := preload("model_builder.gd")
const Sculpt := preload("sdf_sculpt.gd")
const DragonSculptor := preload("dragon_sculptor.gd")

const PLUM: Color = Color("5a5069")
const BONE: Color = Color("eadcbd")
const GOLD: Color = Color("dd9f3c")
const MOSS: Color = Color("7f9f4b")
const PUPIL: Color = Color("2a1c16")
const GLOW: Color = Color("fff3cf")
## Trục Z hướng lên, để mái vòm úp xuống.
const UPWARD: Basis = Basis(Vector3.RIGHT, Vector3.FORWARD, Vector3.UP)
const SIDES: Array[float] = [-1.0, 1.0]

var builder: Builder = Builder.new()
var _skin: Sculpt = Sculpt.new()
var _main: Color
var _soft: Color
var _deep: Color
var _trim: Color
var _boss: bool
var _id: String


func sculpt(id: String, element: String, boss: bool) -> void:
	_id = id
	_boss = boss
	# Ngả màu đất để hợp cảnh; nguyên tố vẫn đọc được từ xa.
	_main = Palette.ELEMENTS[element].lerp(Palette.WOOD, 0.14)
	if element == "dark":
		_main = Color("7a63a6")
	_soft = _main.lerp(BONE, 0.62)
	_deep = _main.lerp(PLUM, 0.72)
	_trim = GOLD if _boss else BONE
	_skin.blend = 0.06
	match _id:
		"ENM_001", "ENM_012", "ENM_021": _beetle()
		"ENM_004": _crab()
		"ENM_008": _spider()
		"ENM_002": _wolf()
		"ENM_003": _bat()
		"ENM_006", "ENM_014": _bird()
		"ENM_007", "ENM_013", "ENM_017", "ENM_019", "ENM_022", "ENM_025": _golem()
		"ENM_010", "ENM_015", "ENM_016": _spirit()
		"ENM_005": _snake()
		_: _lizard()
	builder.shade_corners(0.4, 0.7)


# ── Đồ nghề chung ───────────────────────────────────────────────────────────

func _cover(cell: float) -> void:
	_skin.mesh_into(builder, cell)


## Điểm trên da khi nhìn từ [param center] ra hướng [param out].
func _on(center: Vector3, out: Vector3) -> Vector3:
	return _skin.surface(center + out.normalized() * 0.7, out.normalized())


## Mắt tròn có đốm sáng; [param brow] lớn hơn 0 thì có lông mày xếch vào giữa cho ra vẻ dữ.
func _eye(center: Vector3, out: Vector3, size: float, brow: Color = Color.TRANSPARENT, iris: Color = Color.TRANSPARENT) -> void:
	var way: Vector3 = out.normalized()
	var spot: Vector3 = _on(center, way)
	var look: Basis = DragonSculptor.facing(way)
	var side: float = signf(out.x)
	builder.dome(Color("fffdf6"), spot - way * size * 0.25, Vector3(1.0, 1.12, 0.55) * size, look, 12, 3)
	if iris.a > 0.0:
		builder.dome(iris, spot + way * size * 0.05 - look.x * side * size * 0.1, Vector3(0.8, 0.92, 0.34) * size, look, 12)
	builder.dome(PUPIL, spot + way * size * 0.12 - look.x * side * size * 0.12, Vector3(0.62, 0.76, 0.34) * size, look, 12)
	builder.dome(Color.WHITE, spot + way * size * 0.4 + (look.y * 0.34 - look.x * 0.22) * size, Vector3(0.24, 0.26, 0.1) * size, look, 6, 1)
	if brow.a > 0.0:
		var inner: Vector3 = spot + way * size * 0.42 + (look.y * 0.62 - look.x * side * 1.05) * size
		var outer: Vector3 = spot + way * size * 0.2 + (look.y * 1.45 + look.x * side * 1.1) * size
		builder.tube([inner, inner.lerp(outer, 0.5) + way * size * 0.12, outer], [size * 0.2, size * 0.27, size * 0.08], brow, brow, 5)


## Sừng hoặc vuốt cong: từ gốc theo [param way], uốn dần về [param bend].
func _horn(from: Vector3, way: Vector3, bend: Vector3, length: float, radius: float, color: Color, sides: int = 7) -> void:
	var path: PackedVector3Array = []
	var radii: PackedFloat32Array = []
	for i: int in 5:
		var t: float = i / 4.0
		path.append(from + way.normalized() * length * t + bend * t * t * length)
		radii.append(radius * (1.0 - t * 0.98))
	builder.tube(path, radii, color, color.lightened(0.16), sides)


## Chân nhiều đốt: các điểm khớp, bán kính, màu xen kẽ.
func _leg(path: Array[Vector3], radii: PackedFloat32Array, colors: Array[Color]) -> void:
	for i: int in path.size() - 1:
		_skin.limb(path[i], path[i + 1], radii[i], radii[i + 1], 0, colors[i % colors.size()])


## Càng: bầu càng và hai ngón cong vào nhau.
func _claw(at: Vector3, side: float, size: float, shell: Color, tip: Color) -> void:
	_skin.ball(at, Vector3(0.17, 0.15, 0.2) * size, 0, shell)
	var front: Vector3 = at + Vector3(0, -0.02, 0.13) * size
	_horn(front + Vector3(side * 0.08, 0.02, 0) * size, Vector3(side * 0.35, -0.1, 1), Vector3(-side * 0.75, -0.1, 0), 0.32 * size, 0.09 * size, tip)
	_horn(front + Vector3(-side * 0.07, -0.02, 0) * size, Vector3(-side * 0.25, -0.15, 1), Vector3(side * 0.45, 0, 0), 0.24 * size, 0.065 * size, tip)


## Vòng viền theo hình bầu dục nằm ngang.
func _rim(center: Vector3, radius: Vector2, thick: float, color: Color, from: float = 0.0, to: float = TAU, steps: int = 20) -> void:
	var path: PackedVector3Array = []
	var radii: PackedFloat32Array = []
	for i: int in steps + 1:
		var turn: float = lerpf(from, to, float(i) / steps)
		path.append(center + Vector3(sin(turn) * radius.x, 0, cos(turn) * radius.y))
		radii.append(thick)
	builder.tube(path, radii, color, color, 5)


## Vương miện của trùm: vòng vàng, năm chóp và một viên ngọc.
func _crown(at: Vector3, radius: float, tilt: float = 0.0) -> void:
	var turn: Basis = Basis(Vector3.RIGHT, tilt)
	var path: PackedVector3Array = []
	var radii: PackedFloat32Array = []
	for i: int in 13:
		path.append(at + turn * Vector3(sin(TAU * i / 12), 0, cos(TAU * i / 12)) * radius)
		radii.append(radius * 0.26)
	builder.tube(path, radii, GOLD, GOLD, 5)
	for i: int in 5:
		var angle: float = TAU * i / 5
		var out: Vector3 = Vector3(sin(angle), 0, cos(angle))
		_horn(at + turn * out * radius, turn * (Vector3.UP + out * 0.35), Vector3.ZERO, radius * (1.25 if i == 0 else 1.0), radius * 0.34, GOLD, 5)
	builder.gem(_main.lightened(0.3), at + turn * Vector3(0, 0.0, radius * 1.05), turn * Vector3(0, 0.35, 1), radius * 0.28, radius * 0.45)


# ── Họ bọ ───────────────────────────────────────────────────────────────────

func _beetle() -> void:
	var shell: Vector3 = Vector3(0.52, 0.6, 0.5)
	var middle: Vector3 = Vector3(0, 0.44, -0.12)
	_skin.ball(Vector3(0, 0.42, -0.08), Vector3(0.44, 0.24, 0.54), 0, _deep)
	_skin.ball(Vector3(0, 0.5, 0.5), Vector3(0.27, 0.23, 0.24), 0, _main)
	for side: float in SIDES:
		for i: int in 3:
			var z: float = 0.18 - 0.34 * i
			_leg([Vector3(side * 0.3, 0.36, z), Vector3(side * 0.62, 0.36, z * 1.25), Vector3(side * 0.7, 0.07, z * 1.45)], [0.1, 0.095, 0.06], [_main, _deep])
			_skin.ball(Vector3(side * 0.72, 0.045, z * 1.45 + 0.04), Vector3(0.075, 0.045, 0.1), 0, PLUM)
		_leg([Vector3(side * 0.24, 0.38, 0.4), Vector3(side * 0.46, 0.36, 0.66)], [0.1, 0.09], [_main])
		_claw(Vector3(side * 0.47, 0.29, 0.76), side, 0.9, _main, PLUM)
	_cover(0.07)
	builder.dome(_main, middle, shell, UPWARD, 22, 6)
	# Giáp lưng: đường giữa, hai gân vắt ngang và viền sáng.
	_rim(middle + Vector3(0, 0.015, 0), Vector2(shell.x, shell.y) * 1.02, 0.045, _trim)
	for bow: float in [0.0, 0.42, -0.42]:
		var path: PackedVector3Array = []
		var radii: PackedFloat32Array = []
		for i: int in 11:
			var t: float = lerpf(-1.0, 1.0, i / 10.0)
			var unit: Vector3 = Vector3(bow * sqrt(maxf(1.0 - t * t, 0)) * 1.3, 0, t) if bow != 0.0 else Vector3(0, 0, t)
			unit.y = sqrt(maxf(1.0 - unit.x * unit.x - unit.z * unit.z, 0))
			path.append(middle + unit * Vector3(shell.x, shell.z, shell.y) * 1.01)
			radii.append(0.026 if bow == 0.0 else 0.02)
		builder.tube(path, radii, _deep if bow == 0.0 else _trim, Color.TRANSPARENT, 5)
	var plates: Color = _deep.lerp(PLUM, 0.3)
	for side: float in SIDES:
		for i: int in 3:
			var unit: Vector3 = Vector3(side * (0.36 + 0.05 * i), 0, 0.42 - 0.42 * i)
			unit.y = sqrt(1.0 - unit.x * unit.x - unit.z * unit.z)
			var out: Vector3 = (unit / Vector3(shell.x, shell.z, shell.y)).normalized()
			builder.dome(plates, middle + unit * Vector3(shell.x, shell.z, shell.y) - out * 0.012, Vector3(0.12, 0.13, 0.03), DragonSculptor.facing(out), 6, 2)
		_eye(Vector3(0, 0.5, 0.5), Vector3(side * 0.62, 0.12, 0.8), 0.075, _trim)
		_horn(Vector3(side * 0.12, 0.66, 0.62), Vector3(side * 0.7, 0.8, 0.5), Vector3(side * 0.3, -0.2, 0.2), 0.26, 0.022, _trim, 5)
		_horn(Vector3(side * 0.08, 0.36, 0.7), Vector3(side * 0.2, -0.2, 1), Vector3(-side * 0.5, -0.3, 0), 0.13, 0.035, BONE, 5)
	_horn(Vector3(0, 0.64, 0.66), Vector3(0, 0.5, 1), Vector3(0, 0.75, -0.2), 0.34 if _boss else 0.24, 0.075, _trim)
	if _id == "ENM_012":
		for i: int in 3:
			builder.gem(Color("ffe27a"), Vector3(0, 0.9 - 0.05 * absf(i - 1.0), 0.2 - 0.3 * i), Vector3(0, 1, -0.25), 0.075, 0.26)
	if _boss:
		_crown(Vector3(0, 0.99, 0.02), 0.2, 0.18)


func _crab() -> void:
	var shell: Color = _main.lerp(Color("e2724a"), 0.72)
	var belly: Color = BONE
	var body: Sculpt.Part = _skin.ball(Vector3(0, 0.56, -0.05), Vector3(0.62, 0.3, 0.44), 0, shell)
	body.belly = belly
	body.belly_side = Vector3(0, -1, 0.35).normalized()
	body.belly_edge = 0.3
	_skin.ball(Vector3(0, 0.72, -0.1), Vector3(0.46, 0.2, 0.34), 0, shell.lightened(0.06))
	for side: float in SIDES:
		for i: int in 3:
			var z: float = 0.1 - 0.24 * i
			_leg([Vector3(side * 0.42, 0.46, z), Vector3(side * 0.76, 0.42, z * 1.3), Vector3(side * 0.86, 0.02, z * 1.6)], [0.08, 0.07, 0.03], [shell, shell.darkened(0.12)])
		_leg([Vector3(side * 0.4, 0.46, 0.22), Vector3(side * 0.62, 0.34, 0.5)], [0.09, 0.08], [shell])
		_claw(Vector3(side * 0.56, 0.31, 0.64), side, 1.35, shell, belly)
		_skin.limb(Vector3(side * 0.2, 0.74, 0.24), Vector3(side * 0.22, 0.94, 0.3), 0.05, 0.05, 0, shell)
		_skin.ball(Vector3(side * 0.22, 0.98, 0.31), Vector3.ONE * 0.09, 0, shell)
	for spot: Vector3 in [Vector3(0.2, 0.9, -0.15), Vector3(-0.24, 0.88, -0.2), Vector3(0.02, 0.92, 0.0), Vector3(-0.08, 0.86, -0.34)]:
		_skin.stain(spot, 0.09, shell.lightened(0.28))
	_cover(0.068)
	for side: float in SIDES:
		_eye(Vector3(side * 0.22, 0.98, 0.31), Vector3(side * 0.25, 0.1, 1), 0.075)
		for i: int in 3:
			builder.ellipsoid(shell.lightened(0.05), Vector3(side * (0.44 + 0.07 * i), 0.63, 0.22 - 0.17 * i), Vector3(0.09, 0.055, 0.09), Basis.IDENTITY, 7, 4)
	var mouth: PackedVector3Array = []
	for i: int in 7:
		var bow: float = i / 3.0 - 1.0
		mouth.append(_on(Vector3(0, 0.52, 0), Vector3(bow * 0.34, -0.04 + bow * bow * 0.1, 1)))
	builder.tube(mouth, [0.004, 0.014, 0.016, 0.016, 0.016, 0.014, 0.004], PUPIL.lightened(0.15), Color.TRANSPARENT, 4)


func _spider() -> void:
	var hide: Color = Color("8a6a4e").lerp(_main, 0.25)
	var abdomen: Vector3 = Vector3(0, 0.66, -0.42)
	_skin.ball(abdomen, Vector3(0.42, 0.39, 0.46), 0, _main)
	_skin.ball(Vector3(0, 0.46, 0.26), Vector3(0.33, 0.27, 0.29), 0, hide)
	for side: float in SIDES:
		for i: int in 4:
			var z: float = 0.36 - 0.17 * i
			var far: float = 0.62 - 0.36 * i
			_leg([Vector3(side * 0.24, 0.42, z), Vector3(side * 0.5, 0.62, lerpf(z, far, 0.45)), Vector3(side * 0.72, 0.42, lerpf(z, far, 0.8)), Vector3(side * 0.84, 0.03, far)],
				[0.07, 0.082, 0.07, 0.045], [_main, hide, PLUM])
		_skin.ball(Vector3(side * 0.09, 0.26, 0.54), Vector3(0.075, 0.1, 0.08), 0, BONE)
		_skin.ball(Vector3(side * 0.2, 0.28, 0.5), Vector3(0.06, 0.085, 0.07), 0, BONE.darkened(0.06))
	# Vằn ngang lưng.
	for i: int in 3:
		for k: int in 7:
			var across: float = (k - 3) * 0.3
			var lean: float = -0.55 + 0.55 * i
			var out: Vector3 = Vector3(sin(across), cos(across) * cos(lean), sin(lean) * -1.0).normalized()
			_skin.stain(_on(abdomen, out), 0.085, (MOSS if i == 1 else BONE).lerp(_main, 0.15))
	_cover(0.068)
	for side: float in SIDES:
		_eye(Vector3(0, 0.46, 0.26), Vector3(side * 0.36, 0.12, 1), 0.085)
		builder.dome(PUPIL, _on(Vector3(0, 0.46, 0.26), Vector3(side * 0.8, 0.45, 0.8)), Vector3(0.045, 0.045, 0.03), DragonSculptor.facing(Vector3(side * 0.8, 0.45, 0.8).normalized()), 8)
		builder.dome(PUPIL, _on(Vector3(0, 0.46, 0.26), Vector3(side * 0.24, 0.62, 0.85)), Vector3(0.038, 0.038, 0.026), DragonSculptor.facing(Vector3(side * 0.24, 0.62, 0.85).normalized()), 8)
		_horn(Vector3(side * 0.09, 0.19, 0.58), Vector3(0, -1, 0.3), Vector3(0, 0, -0.4), 0.12, 0.035, PLUM, 5)


# ── Thú ─────────────────────────────────────────────────────────────────────

func _wolf() -> void:
	var fur: Color = _main.lerp(PLUM, 0.3)
	var tan: Color = Color("b98352").lerp(_main, 0.2)
	var torso: Sculpt.Part = _skin.limb(Vector3(0, 0.62, -0.38), Vector3(0, 0.68, 0.16), 0.2, 0.26, 0, fur)
	torso.belly = BONE
	torso.belly_side = Vector3(0, -1, 0.2).normalized()
	var chest: Sculpt.Part = _skin.ball(Vector3(0, 0.74, 0.24), Vector3(0.27, 0.31, 0.24), 0, fur)
	chest.belly = BONE
	chest.belly_side = Vector3(0, -0.25, 1).normalized()
	_skin.limb(Vector3(0, 0.84, 0.24), Vector3(0, 1.05, 0.36), 0.2, 0.18, 0, fur)
	_skin.ball(Vector3(0, 1.12, 0.42), Vector3(0.235, 0.205, 0.215), 0, fur)
	var muzzle: Sculpt.Part = _skin.limb(Vector3(0, 1.06, 0.54), Vector3(0, 1.03, 0.76), 0.115, 0.075, 0, BONE)
	muzzle.belly = BONE.darkened(0.03)
	for side: float in SIDES:
		_skin.ball(Vector3(side * 0.13, 1.05, 0.49), Vector3(0.11, 0.1, 0.12), 0, BONE)
		for front: bool in [true, false]:
			var hip: Vector3 = Vector3(side * 0.16, 0.56, 0.2 if front else -0.36)
			var knee: Vector3 = Vector3(side * 0.18, 0.3, 0.22 if front else -0.44)
			var foot: Vector3 = Vector3(side * 0.18, 0.08, 0.22 if front else -0.38)
			_skin.limb(hip, knee, 0.12 if front else 0.15, 0.085, 0, tan)
			_skin.limb(knee, foot, 0.08, 0.075, 0, BONE)
			_skin.ball(foot + Vector3(0, -0.02, 0.04), Vector3(0.095, 0.062, 0.12), 0, BONE)
	_leg([Vector3(0, 0.68, -0.5), Vector3(0, 0.8, -0.74), Vector3(0, 1.02, -0.86), Vector3(0, 1.22, -0.84)], [0.09, 0.14, 0.13, 0.03], [fur, fur, BONE])
	_cover(0.058)
	for side: float in SIDES:
		_eye(Vector3(0, 1.12, 0.42), Vector3(side * 0.5, 0.18, 0.9), 0.052, fur.darkened(0.2), GOLD)
		for inner: bool in [false, true]:
			builder.blade(Color("d9a58a") if inner else fur, Color("d9a58a") if inner else fur.darkened(0.12), Vector3(side * 0.14, 1.24, 0.4 + (0.022 if inner else 0.0)), Vector3(side * 0.22, 1, -0.1),
				Vector3(side * 0.25, 0, 1), 0.2 if inner else 0.27, 0.055 if inner else 0.095, [Vector2(0, 0.9), Vector2(0.35, 1.0), Vector2(1, 0)], 0.3)
		# Bờm rêu quanh cổ và má.
		for i: int in 5:
			var turn: float = 0.35 + i * 0.5
			var out: Vector3 = Vector3(side * sin(turn), cos(turn), 0)
			builder.blade(_main if i % 2 == 0 else fur, _main.lightened(0.12), Vector3(0, 0.88, 0.22) + out * 0.19, out * 0.55 + Vector3(0, -0.25, -0.75), out, 0.3, 0.1)
		builder.blade(BONE, fur, Vector3(side * 0.19, 1.06, 0.4), Vector3(side * 0.6, -0.35, -0.6), Vector3(side, 0, 0.4), 0.2, 0.075)
	for i: int in 4:
		builder.blade(_main, _main.lightened(0.15), Vector3(0, 0.98 - 0.075 * i, 0.12 - 0.16 * i), Vector3(0, 0.5, -1), Vector3.UP, 0.24, 0.09)
	builder.ellipsoid(PUPIL, Vector3(0, 1.075, 0.83), Vector3(0.05, 0.038, 0.035), Basis.IDENTITY, 8, 5)
	for i: int in 3:
		builder.rock(MOSS.lightened(0.05), Vector3(0.09 - 0.09 * i, 0.86 - 0.02 * i, 0.02 - 0.17 * i), Vector3(0.09, 0.05, 0.09), 31 + i)


func _bat() -> void:
	var fur: Color = _main.lerp(PLUM, 0.6)
	var skin: Color = Color("c98f86")
	_skin.ball(Vector3(0, 0.62, 0), Vector3(0.24, 0.29, 0.22), 0, fur)
	_skin.ball(Vector3(0, 1.0, 0.06), Vector3(0.31, 0.27, 0.27), 0, fur.lightened(0.04))
	_skin.ball(Vector3(0, 0.93, 0.28), Vector3(0.13, 0.09, 0.09), 0, fur.lightened(0.14))
	for side: float in SIDES:
		_skin.ball(Vector3(side * 0.13, 0.4, 0.02), Vector3(0.1, 0.12, 0.1), 0, fur)
		_leg([Vector3(side * 0.2, 0.74, 0), Vector3(side * 0.44, 0.94, -0.04), Vector3(side * 0.62, 1.12, -0.06)], [0.055, 0.045, 0.035], [fur])
	_cover(0.058)
	for side: float in SIDES:
		var wrist: Vector3 = Vector3(side * 0.62, 1.12, -0.06)
		var tips: Array[Vector3] = [Vector3(side * 1.12, 1.0, -0.12), Vector3(side * 1.02, 0.66, -0.12), Vector3(side * 0.72, 0.48, -0.1), Vector3(side * 0.4, 0.5, -0.06), Vector3(side * 0.18, 0.58, -0.02)]
		var rim: PackedVector3Array = [tips[0]]
		for i: int in tips.size() - 1:
			rim.append(tips[i].lerp(tips[i + 1], 0.5).lerp(wrist, 0.2))
			rim.append(tips[i + 1])
		rim.append(Vector3(side * 0.2, 0.76, 0))
		builder.membrane(fur.lerp(skin, 0.25), fur.darkened(0.08), wrist, rim, Vector3(0, 0.1, 1))
		for i: int in 3:
			builder.tube([wrist, wrist.lerp(tips[i], 0.55) + Vector3(0, 0.03, 0.02), tips[i]], [0.03, 0.022, 0.006], fur.darkened(0.1), Color.TRANSPARENT, 5)
		_horn(wrist, Vector3(side * 0.2, 1, 0), Vector3(-side * 0.4, 0, 0), 0.12, 0.03, BONE, 5)
		for inner: bool in [false, true]:
			builder.blade(skin if inner else fur, skin.lightened(0.05) if inner else fur.darkened(0.06), Vector3(side * 0.17, 1.16, 0.08 + (0.03 if inner else 0.0)), Vector3(side * 0.42, 1, -0.05), Vector3(-side * 0.15, 0, 1),
				0.36 if inner else 0.47, 0.085 if inner else 0.135, [Vector2(0, 0.7), Vector2(0.4, 1.0), Vector2(0.75, 0.6), Vector2(1, 0)], 0.22)
		_eye(Vector3(0, 1.0, 0.06), Vector3(side * 0.42, 0.08, 1), 0.075, fur.darkened(0.25), GOLD)
		_horn(Vector3(side * 0.05, 0.885, 0.35), Vector3(0, -1, 0.15), Vector3.ZERO, 0.07, 0.02, BONE, 5)
		for toe: int in 3:
			_horn(Vector3(side * 0.13 + (toe - 1) * 0.045, 0.32, 0.06), Vector3(0, -0.8, 0.6), Vector3(0, -0.6, 0), 0.12, 0.024, GOLD, 5)
	for i: int in 7:
		var turn: float = (i - 3) * 0.42
		builder.blade(BONE, BONE.lightened(0.1), Vector3(sin(turn) * 0.17, 0.79, cos(turn) * 0.16), Vector3(sin(turn) * 0.45, -1, cos(turn) * 0.45), Vector3(sin(turn), 0.3, cos(turn)), 0.2, 0.075)
	builder.dome(skin, _on(Vector3(0, 0.95, 0.2), Vector3(0, 0.15, 1)), Vector3(0.05, 0.038, 0.025), Basis.IDENTITY, 8)
	for spot: Vector3 in [Vector3(0.14, 0.66, -0.2), Vector3(-0.12, 0.76, -0.19), Vector3(0.02, 0.54, -0.21), Vector3(-0.16, 1.22, -0.06), Vector3(0.1, 1.2, -0.12)]:
		builder.rock(_main.lerp(BONE, 0.15), spot, Vector3(0.11, 0.09, 0.08), int(spot.x * 100) + 50)


func _bird() -> void:
	var owl: bool = _id == "ENM_014"
	var body: Sculpt.Part = _skin.ball(Vector3(0, 0.66, 0), Vector3(0.28, 0.37, 0.27), 0, _main)
	body.belly = BONE.lightened(0.05)
	body.belly_side = Vector3(0, -0.05, 1).normalized()
	body.belly_edge = 0.35
	_skin.ball(Vector3(0, 1.1, 0.06), Vector3(0.29, 0.26, 0.26), 0, _main)
	for side: float in SIDES:
		_skin.ball(Vector3(side * 0.115, 1.1, 0.24), Vector3(0.125, 0.135, 0.075), 0, BONE.lightened(0.05))
		_skin.limb(Vector3(side * 0.12, 0.4, 0), Vector3(side * 0.13, 0.2, 0.02), 0.11, 0.06, 0, BONE)
		_leg([Vector3(side * 0.22, 0.86, 0), Vector3(side * 0.5, 1.0, -0.04), Vector3(side * 0.72, 0.96, -0.04)], [0.09, 0.075, 0.05], [_main])
	_cover(0.06)
	var gold: Color = GOLD.lerp(_main, 0.12)
	for side: float in SIDES:
		# Ba lớp lông cánh, lớp ngoài dài và sẫm nhất.
		for i: int in 7:
			var t: float = i / 6.0
			var root: Vector3 = Vector3(side * lerpf(0.26, 0.74, t), lerpf(0.86, 0.95, t), -0.05)
			var way: Vector3 = Vector3(side * lerpf(0.12, 1.05, t), -1.0 + t * 0.35, -0.12)
			builder.blade(gold, _deep, root, way, Vector3(0, 0, 1), lerpf(0.34, 0.56, t), 0.085, [Vector2(0, 0.5), Vector2(0.4, 1), Vector2(0.8, 0.85), Vector2(1, 0.1)], 0.1)
			if i < 6:
				builder.blade(_main, _main.lightened(0.18), root + Vector3(0, 0.05, 0.035), way, Vector3(0, 0, 1), lerpf(0.2, 0.3, t), 0.08, [Vector2(0, 0.6), Vector2(0.45, 1), Vector2(1, 0.15)], 0.14)
		_eye(Vector3(0, 1.1, 0.06), Vector3(side * 0.46, 0.08, 1), 0.085, _main.darkened(0.18), GOLD.lightened(0.2))
		builder.blade(_main, _main.darkened(0.2), Vector3(side * 0.13, 1.28, 0.1), Vector3(side * 0.7, 1, -0.1 if owl else -0.8), Vector3(0, 0.3, 1), 0.32 if owl else 0.26, 0.08)
		for toe: int in 3:
			_horn(Vector3(side * 0.13, 0.07, 0.04), Vector3((toe - 1) * 0.6, -0.12, 1), Vector3(0, -0.25, 0), 0.19, 0.042, GOLD, 5)
		builder.tube([Vector3(side * 0.13, 0.24, 0.02), Vector3(side * 0.13, 0.06, 0.04)], [0.045, 0.045], GOLD, Color.TRANSPARENT, 6)
	# Lông ngực xếp vảy.
	for row: int in 3:
		for i: int in 5 - row:
			var turn: float = (i - (4 - row) / 2.0) * 0.36
			var out: Vector3 = Vector3(sin(turn), 0, cos(turn))
			var spot: Vector3 = _on(Vector3(0, 0.84 - row * 0.15, 0), out)
			builder.blade(BONE, BONE.darkened(0.12), spot - out * 0.01, Vector3(0, -1, 0) + out * 0.18, out, 0.15, 0.062, [Vector2(0, 0.7), Vector2(0.5, 1), Vector2(1, 0.1)], 0.16)
	builder.tube([Vector3(0, 1.09, 0.27), Vector3(0, 1.06, 0.4), Vector3(0, 0.95, 0.45)], [0.07, 0.055, 0.004], GOLD, GOLD.darkened(0.12), 8)
	for i: int in 5:
		builder.blade(_main, _deep, Vector3(0, 0.46, -0.2), Vector3((i - 2) * 0.22, -0.55, -1), Vector3.UP, 0.42, 0.085, [Vector2(0, 0.5), Vector2(0.5, 1), Vector2(1, 0.1)])
	if owl:
		for i: int in 3:
			builder.gem(_main.lightened(0.45), Vector3((i - 1) * 0.1, 1.32, 0.06), Vector3((i - 1) * 0.35, 1, -0.15), 0.045, 0.2 if i == 1 else 0.14)
	else:
		for i: int in 3:
			builder.blade(_main.lightened(0.1), GOLD, Vector3((i - 1) * 0.06, 1.33, -0.02), Vector3((i - 1) * 0.35, 0.8, -1), Vector3(0, 1, 0.5), 0.34, 0.055)


# ── Người đá ────────────────────────────────────────────────────────────────

func _golem() -> void:
	var guardian: bool = _boss or _id in ["ENM_013", "ENM_019"]
	var stone: Color = _main.lerp(Color("a08a6c"), 0.35)
	var light: Color = stone.lightened(0.14)
	var joint: Color = _deep.lerp(PLUM, 0.35)
	var band: Color = GOLD if guardian or _id == "ENM_017" else BONE.darkened(0.12)
	builder.box(joint, Vector3(0.36, 0.26, 0.3), Vector3(0, 0.5, 0), Vector3.ZERO, 0.07)
	builder.box(stone, Vector3(0.5, 0.17, 0.38), Vector3(0, 0.42, 0), Vector3.ZERO, 0.06)
	builder.box(light, Vector3(0.66, 0.5, 0.5), Vector3(0, 0.62, 0), Vector3.ZERO, 0.11, Vector2(1.24, 1.06))
	for side: float in SIDES:
		builder.box(stone, Vector3(0.36, 0.26, 0.12), Vector3(side * 0.19, 0.8, 0.225), Vector3(-6, side * 10, side * -5), 0.05)
		builder.box(joint, Vector3(0.2, 0.26, 0.22), Vector3(side * 0.17, 0.22, 0), Vector3.ZERO, 0.05)
		builder.box(stone, Vector3(0.3, 0.22, 0.31), Vector3(side * 0.18, 0.28, 0.02), Vector3(0, 0, side * 4), 0.07)
		builder.box(light, Vector3(0.31, 0.19, 0.34), Vector3(side * 0.2, 0.11, 0.02), Vector3.ZERO, 0.06, Vector2(0.86, 0.86))
		builder.box(stone, Vector3(0.31, 0.13, 0.42), Vector3(side * 0.2, 0, 0.06), Vector3.ZERO, 0.05, Vector2(0.88, 0.86))
		builder.box(light, Vector3(0.4, 0.34, 0.46), Vector3(side * 0.5, 0.84, 0), Vector3(0, 0, side * -14), 0.1, Vector2(0.78, 0.82))
		builder.box(joint, Vector3(0.22, 0.26, 0.23), Vector3(side * 0.57, 0.64, 0.02), Vector3(0, 0, side * 8), 0.05)
		builder.box(stone, Vector3(0.34, 0.34, 0.37), Vector3(side * 0.62, 0.4, 0.05), Vector3(-6, 0, side * 4), 0.08, Vector2(0.84, 0.86))
		builder.box(band, Vector3(0.37, 0.08, 0.4), Vector3(side * 0.625, 0.41, 0.05), Vector3(-6, 0, side * 4), 0.03)
		builder.box(joint, Vector3(0.27, 0.17, 0.29), Vector3(side * 0.64, 0.26, 0.07), Vector3.ZERO, 0.06)
		for i: int in 3:
			builder.box(stone, Vector3(0.09, 0.16, 0.12), Vector3(side * 0.64 + (i - 1) * 0.095, 0.17, 0.17), Vector3(14, 0, 0), 0.03)
	# Đầu: hốc mặt tối, mắt sáng, gờ mày đè xuống.
	builder.box(joint, Vector3(0.26, 0.14, 0.24), Vector3(0, 1.08, 0.04), Vector3.ZERO, 0.05)
	builder.box(stone, Vector3(0.36, 0.26, 0.32), Vector3(0, 1.14, 0.06), Vector3.ZERO, 0.07, Vector2(1.06, 1.0))
	builder.box(joint, Vector3(0.28, 0.085, 0.05), Vector3(0, 1.255, 0.205), Vector3.ZERO, 0.02)
	builder.box(light, Vector3(0.46, 0.11, 0.42), Vector3(0, 1.345, 0.07), Vector3(5, 0, 0), 0.04)
	for side: float in SIDES:
		builder.least_light = 1.0
		builder.dome(GLOW, Vector3(side * 0.075, 1.297, 0.226), Vector3(0.036, 0.028, 0.018), Basis.IDENTITY, 8)
		builder.least_light = 0.0
	builder.dome(band, Vector3(0, 0.95, 0.285), Vector3(0.115, 0.115, 0.045), Basis.IDENTITY, 12)
	builder.dome(_main.lightened(0.3) if guardian else stone.darkened(0.2), Vector3(0, 0.95, 0.315), Vector3(0.065, 0.065, 0.04), Basis.IDENTITY, 8)
	if guardian:
		for side: float in SIDES:
			builder.tube([Vector3(side * 0.16, 1.44, 0.07), Vector3(side * 0.27, 1.52, 0.07), Vector3(side * 0.27, 1.66, 0.07), Vector3(side * 0.18, 1.7, 0.07)], [0.05, 0.05, 0.045, 0.035], band, Color.TRANSPARENT, 5)
	if _id in ["ENM_019", "ENM_022"]:
		for i: int in 6:
			var spot: Vector3 = [Vector3(0.5, 1.2, 0), Vector3(-0.54, 1.19, 0.05), Vector3(0.14, 1.47, 0.0), Vector3(-0.2, 1.12, 0.1), Vector3(0.62, 0.74, 0.1), Vector3(-0.22, 0.31, 0.12)][i]
			builder.ellipsoid(MOSS.lightened(0.04 * (i % 3)), spot, Vector3(0.17, 0.06, 0.16) if i < 2 else Vector3(0.11, 0.05, 0.1), Basis.IDENTITY, 8, 4, 0.12, i)
	if _id in ["ENM_017", "ENM_025"]:
		for side: float in SIDES:
			for i: int in 3:
				builder.gem(Color("bff0e6") if _id == "ENM_017" else Color("fff0b0"), Vector3(side * (0.44 + 0.1 * i), 1.15, -0.05 + 0.04 * i), Vector3(side * (0.1 + 0.3 * i), 1, -0.15), 0.07, 0.36 - 0.07 * i)
	if _boss:
		for i: int in 5:
			var turn: float = (i - 2) * 0.42
			builder.gem(_main.lightened(0.25), Vector3(sin(turn) * 0.28, 1.05 + cos(turn) * 0.06, -0.2), Vector3(sin(turn), cos(turn), -0.45), 0.09, 0.42 if i == 2 else 0.32)


# ── Hồn ma ──────────────────────────────────────────────────────────────────

func _spirit() -> void:
	var tone: Color = _main if _id != "ENM_010" else _main.lerp(Color("6fa9c9"), 0.4)
	var low: Color = tone.lerp(PLUM, 0.35)
	_skin.blend = 0.09
	_skin.ball(Vector3(0, 0.56, 0), Vector3(0.36, 0.34, 0.32), 0, tone)
	_skin.ball(Vector3(0, 1.0, 0.02), Vector3(0.37, 0.36, 0.35), 0, tone.lightened(0.06))
	_leg([Vector3(0, 1.24, -0.06), Vector3(0.02, 1.44, -0.16), Vector3(0.06, 1.54, -0.32), Vector3(0.1, 1.5, -0.44)], [0.2, 0.12, 0.075, 0.03], [tone])
	_leg([Vector3(0, 0.4, -0.16), Vector3(0.04, 0.3, -0.42), Vector3(0.12, 0.38, -0.66), Vector3(0.16, 0.56, -0.74)], [0.24, 0.16, 0.09, 0.03], [tone, low, low])
	for side: float in SIDES:
		_leg([Vector3(side * 0.3, 0.68, 0.08), Vector3(side * 0.4, 0.52, 0.24)], [0.09, 0.075], [low])
	_cover(0.064)
	var face: Vector3 = Vector3(0, 0.98, 0.0)
	var way: Basis = Basis.IDENTITY
	builder.least_light = 0.55
	builder.dome(Color("3a3048"), Vector3(0, 0.98, 0.26), Vector3(0.265, 0.235, 0.13), way, 18, 4)
	builder.least_light = 1.0
	for side: float in SIDES:
		builder.dome(GLOW, Vector3(side * 0.105, 0.99, 0.365), Vector3(0.05, 0.078, 0.03), DragonSculptor.facing(Vector3(side * 0.3, 0, 1).normalized()), 10)
	builder.least_light = 0.0
	# Viền mũ nhọn cằm, trên trán có ba cánh hoa văn.
	var hood: PackedVector3Array = []
	var radii: PackedFloat32Array = []
	for i: int in 25:
		var turn: float = TAU * i / 24
		var drop: float = 1.0 + 0.2 * pow(maxf(-cos(turn), 0.0), 6.0)
		hood.append(face + Vector3(sin(turn) * 0.28, cos(turn) * 0.255 * drop, 0.29 - 0.05 * absf(sin(turn))))
		radii.append(0.036)
	builder.tube(hood, radii, BONE, Color.TRANSPARENT, 6)
	for i: int in 5:
		var turn: float = (i - 2) * 0.42
		var out: Vector3 = Vector3(sin(turn), cos(turn), 0)
		var root: Vector3 = face + Vector3(out.x * 0.28, out.y * 0.255, 0.27)
		if _id == "ENM_010":
			builder.gem(Color("e4f8ff"), root, out + Vector3(0, 0.1, 0.1), 0.045, 0.24 if i == 2 else 0.16)
		else:
			builder.blade(BONE, _main.lightened(0.3), root, out + Vector3(0, 0, -0.3), Vector3(0, 0.2, 1), 0.2 if i == 2 else 0.15, 0.07)
	if _id == "ENM_015":
		for side: float in SIDES:
			_horn(Vector3(side * 0.24, 1.24, 0.06), Vector3(side, 0.7, 0), Vector3(-side * 0.5, 0.6, 0), 0.32, 0.06, PLUM.darkened(0.2))
	elif _id == "ENM_016":
		for side: float in SIDES:
			for i: int in 3:
				builder.blade(MOSS.lerp(_main, 0.4), _main.lightened(0.3), Vector3(side * 0.3, 0.72 - 0.05 * i, -0.06), Vector3(side, 0.7 - 0.55 * i, -0.4), Vector3(0, 0.4, 1), 0.36 - 0.05 * i, 0.085)


# ── Bò sát ──────────────────────────────────────────────────────────────────

func _snake() -> void:
	var path: Array[Vector3] = [Vector3(-0.62, 0.34, -0.62), Vector3(-0.66, 0.14, -0.46), Vector3(-0.42, 0.13, -0.2), Vector3(0.0, 0.15, -0.36), Vector3(0.42, 0.17, -0.3), Vector3(0.52, 0.18, 0.04),
		Vector3(0.26, 0.2, 0.28), Vector3(-0.06, 0.24, 0.26), Vector3(-0.14, 0.42, 0.06), Vector3(-0.06, 0.68, 0.0), Vector3(0, 0.92, 0.1), Vector3(0, 1.08, 0.2)]
	var thick: PackedFloat32Array = [0.025, 0.07, 0.11, 0.14, 0.16, 0.175, 0.185, 0.19, 0.185, 0.17, 0.155, 0.15]
	for i: int in path.size() - 1:
		var part: Sculpt.Part = _skin.limb(path[i], path[i + 1], thick[i], thick[i + 1], 0, _main if i % 2 == 0 else _main.darkened(0.08))
		part.belly = BONE
		part.belly_side = Vector3(0, -1, 0.1).normalized() if i < 7 else Vector3(0, -0.2, 1).normalized()
		part.belly_edge = 0.5
	_skin.ball(Vector3(0, 1.16, 0.26), Vector3(0.22, 0.17, 0.21), 0, _main)
	_skin.limb(Vector3(0, 1.12, 0.38), Vector3(0, 1.09, 0.55), 0.13, 0.095, 0, _main.lightened(0.08))
	_cover(0.062)
	# Khoang bụng sáng vắt ngang cổ.
	for i: int in 5:
		var t: float = i / 4.0
		var spot: Vector3 = Vector3(-0.12, 0.42, 0.06).lerp(Vector3(0, 0.96, 0.12), t) + Vector3(0, 0, 0)
		var band: PackedVector3Array = []
		for k: int in 5:
			var bow: float = k / 2.0 - 1.0
			band.append(_on(spot, Vector3(bow * 0.9, -0.05, 1)) + Vector3(0, bow * bow * 0.02, 0))
		builder.tube(band, [0.004, 0.016, 0.018, 0.016, 0.004], BONE.darkened(0.16), Color.TRANSPARENT, 4)
	for i: int in range(2, path.size()):
		var back: Vector3 = Vector3.UP if i < 8 else Vector3(0, 0.45, -1).normalized()
		for half: float in [0.0, 0.5]:
			if i + half > path.size() - 1:
				continue
			var from: Vector3 = path[i].lerp(path[mini(i + 1, path.size() - 1)], half)
			_horn(_on(from, back) - back * 0.015, back + Vector3(0, 0.1, -0.35), Vector3.ZERO, 0.11, 0.035, GOLD, 5)
	for side: float in SIDES:
		_eye(Vector3(0, 1.16, 0.26), Vector3(side * 0.66, 0.24, 0.8), 0.055, BONE, GOLD)
		_horn(Vector3(side * 0.11, 1.28, 0.18), Vector3(side * 0.45, 1, -0.6), Vector3(0, 0.45, 0.1), 0.3, 0.05, BONE)
		builder.blade(_main.lightened(0.15), GOLD, Vector3(side * 0.18, 1.12, 0.2), Vector3(side, 0.1, -0.7), Vector3(0, 1, 0.3), 0.22, 0.07)
		_horn(Vector3(side * 0.06, 1.03, 0.58), Vector3(0, -1, 0.1), Vector3.ZERO, 0.08, 0.02, BONE, 5)
		builder.blade(BONE, GOLD, path[0], Vector3(side * 0.5, 1, -0.2), Vector3(0, 0.2, 1), 0.2, 0.06)


func _lizard() -> void:
	var croc: bool = _id == "ENM_011"
	var sea: bool = _id == "ENM_023"
	var mount: bool = _id == "ENM_024"
	var hide: Color = _main.lerp(Color("7d8a55"), 0.25) if croc else _main
	var torso: Sculpt.Part = _skin.limb(Vector3(0, 0.48, -0.34), Vector3(0, 0.52, 0.16), 0.27, 0.3, 0, hide)
	torso.belly = BONE
	torso.belly_side = Vector3(0, -1, 0.35).normalized()
	torso.belly_edge = 0.35
	var neck: Sculpt.Part = _skin.limb(Vector3(0, 0.62, 0.24), Vector3(0, 0.92, 0.44), 0.22, 0.19, 0, hide)
	neck.belly = BONE
	neck.belly_side = Vector3(0, -0.35, 1).normalized()
	var skull: Vector3 = Vector3(0, 1.02, 0.5)
	_skin.ball(skull, Vector3(0.25, 0.21, 0.24), 0, hide)
	var reach: float = 0.92 if croc else 0.8
	var snout: Sculpt.Part = _skin.limb(skull + Vector3(0, -0.06, 0.12), Vector3(0, 0.92, reach), 0.155, 0.1 if croc else 0.12, 0, hide.lightened(0.05))
	snout.belly = BONE
	snout.belly_side = Vector3(0, -1, 0.1).normalized()
	for side: float in SIDES:
		_skin.ball(skull + Vector3(side * 0.13, 0.1, 0.1), Vector3(0.09, 0.07, 0.1), 0, hide.darkened(0.08))
		for front: bool in [true, false]:
			var hip: Vector3 = Vector3(side * 0.24, 0.42, 0.18 if front else -0.38)
			var knee: Vector3 = Vector3(side * 0.36, 0.25, 0.22 if front else -0.42)
			var foot: Vector3 = Vector3(side * 0.37, 0.08, 0.28 if front else -0.34)
			_skin.limb(hip, knee, 0.15, 0.12, 0, hide)
			_skin.limb(knee, foot, 0.115, 0.1, 0, hide)
			_skin.ball(foot + Vector3(0, -0.01, 0.04), Vector3(0.12, 0.075, 0.14), 0, hide.darkened(0.05))
	var tail: Array[Vector3] = [Vector3(0, 0.46, -0.55), Vector3(0.05, 0.32, -0.85), Vector3(0.18, 0.24, -1.08), Vector3(0.36, 0.28, -1.22)]
	_leg(tail, [0.22, 0.15, 0.09, 0.03], [hide])
	_cover(0.071)
	for side: float in SIDES:
		_eye(skull + Vector3(0, 0.02, 0), Vector3(side * 0.72, 0.2, 0.75), 0.06, hide.darkened(0.25), GOLD)
		for front: float in [0.28, -0.34]:
			for toe: int in 3:
				_horn(Vector3(side * 0.37 + (toe - 1) * 0.07, 0.06, front + 0.15), Vector3((toe - 1) * 0.2, -0.05, 1), Vector3(0, -0.4, 0), 0.09, 0.032, BONE, 5)
		var way: Vector3 = Vector3(side * 0.35, 0.8, 0.8)
		builder.dome(PUPIL, _on(Vector3(0, 0.92, reach), way), Vector3(0.022, 0.018, 0.01), DragonSculptor.facing(way.normalized()), 6, 1)
		if sea:
			for i: int in 3:
				builder.blade(_soft, _main.lightened(0.2), skull + Vector3(side * 0.2, 0.02 - 0.05 * i, -0.04), Vector3(side, 0.7 - 0.6 * i, -0.5), Vector3(0, 0.2, 1), 0.34, 0.09)
		elif not croc:
			var long: float = 0.5 if _boss else (0.4 if _id == "ENM_020" else 0.28)
			_horn(skull + Vector3(side * 0.13, 0.15, -0.06), Vector3(side * 0.5, 1, -0.45), Vector3(side * -0.15, 0.4, 0.35), long, 0.065, _trim)
			_horn(skull + Vector3(side * 0.21, -0.04, -0.06), Vector3(side, 0.05, -0.6), Vector3.ZERO, 0.14, 0.045, BONE, 5)
	if croc:
		for side: float in SIDES:
			for i: int in 4:
				_horn(Vector3(side * 0.105, 0.9, 0.98 - 0.1 * i), Vector3(side * 0.25, -1, 0), Vector3.ZERO, 0.07, 0.02, BONE, 4)
	# Dãy tấm giáp trên lưng, nhỏ dần về đuôi; mỗi loài một chất.
	for i: int in 6:
		var from: Vector3 = [Vector3(0, 0.74, 0.22), Vector3(0, 0.54, 0.02), Vector3(0, 0.52, -0.2), Vector3(0, 0.5, -0.42), Vector3(0.03, 0.38, -0.7), Vector3(0.12, 0.28, -0.96)][i]
		var spot: Vector3 = _on(from, Vector3.UP)
		var size: float = [0.75, 1.0, 1.1, 1.0, 0.75, 0.5][i]
		match _id:
			"ENM_009": builder.blade(Color("ffb23e"), Color("e8452a"), spot - Vector3(0, 0.03, 0), Vector3(0, 1, -0.55), Vector3(1, 0, 0), 0.3 * size, 0.12 * size, [Vector2(0, 0.8), Vector2(0.3, 1), Vector2(0.7, 0.45), Vector2(1, 0)], 0.35)
			"ENM_018": builder.gem(Color("ffe27a"), spot - Vector3(0, 0.03, 0), Vector3(0, 1, -0.5), 0.07 * size, 0.3 * size, 5)
			"ENM_023": builder.blade(_main.lightened(0.12), _soft, spot - Vector3(0, 0.03, 0), Vector3(0, 1, -0.6), Vector3(1, 0, 0), 0.34 * size, 0.14 * size)
			_:
				var plate: Color = PLUM if not mount else Color("8d8576")
				for side: float in SIDES:
					builder.rock(plate, spot + Vector3(side * 0.12 * size, -0.02, 0), Vector3(0.13, 0.08, 0.13) * size, 11 + i)
				builder.gem(plate.lightened(0.06), spot - Vector3(0, 0.02, 0), Vector3(0, 1, -0.4), 0.085 * size, (0.38 if mount else 0.22) * size, 5)
				if mount and i > 0 and i < 4:
					builder.gem(Color("f7f4ec"), spot + Vector3(0, 0.23, -0.09) * size, Vector3(0, 1, -0.4), 0.05 * size, 0.18 * size, 5)
	if _id == "ENM_009":
		for i: int in 3:
			builder.blade(Color("ffb23e"), Color("e8452a"), tail[3] - Vector3(0, 0.02, 0), Vector3(0.3 + (i - 1) * 0.5, 1, -0.4), Vector3(0, 0.2, 1), 0.34 if i == 1 else 0.24, 0.08, [Vector2(0, 0.6), Vector2(0.35, 1), Vector2(1, 0)], 0.4)
	elif sea:
		for side: float in SIDES:
			builder.blade(_main.lightened(0.12), _soft, tail[3], Vector3(0.6, side * 0.8 + 0.4, -0.6), Vector3(1, 0, 0.6), 0.34, 0.12)
	if _boss:
		_crown(skull + Vector3(0, 0.19, -0.02), 0.15, -0.15)
