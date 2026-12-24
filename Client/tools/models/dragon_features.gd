extends RefCounted
## Nét riêng của từng loài: sừng, mào, tai, bờm, mai, cần đèn. Thân chung nằm ở dragon_sculptor.gd.
## [method shape] nặn thêm khối vào da trước khi phủ lưới; [method dress] gắn mảnh rời sau đó.

const Specs := preload("dragon_specs.gd")
const Sculptor := preload("dragon_sculptor.gd")
const Builder := preload("model_builder.gd")

var _s: Sculptor
var _spec: Specs.Spec
var _b: Builder


func _init(sculptor: Sculptor, spec: Specs.Spec) -> void:
	_s = sculptor
	_spec = spec
	_b = sculptor.builder


# ── Khối liền da ────────────────────────────────────────────────────────────

func shape() -> void:
	var g: float = _spec.girth
	var chest: int = _s.bone("chest")
	var neck: int = _s.bone("neck_01")
	var skull: int = _s.bone("head")
	if _spec.horn == Specs.Horn.NOSE:
		# Sừng đá tù đơn độc trên sống mũi, đầu vuông.
		_s.skin.limb(_s.on_head(0, 0.02, 0.36), _s.on_head(0, 0.20, 0.44), 0.10, 0.075, skull, _spec.horn_color)
		_s.skin.ball(_s.on_head(0, 0.10, 0.02), Vector3(0.38, 0.27, 0.33), skull, _spec.skin)
	for extra: Specs.Extra in _spec.extras:
		match extra:
			Specs.Extra.MANE:
				for i: int in 9:
					var turn: float = (i % 3 - 1) * 0.95
					var row: int = i / 3
					var middle: Vector3 = [Vector3(0, 0.94, 0.30), Vector3(0, 0.76, 0.12), Vector3(0, 0.66, -0.14)][row]
					var wide: float = [0.20, 0.27, 0.27][row] * g
					_s.skin.ball(middle + Vector3(sin(turn) * wide, cos(turn) * wide * 0.75, -0.05), Vector3.ONE * 0.155, neck if row == 0 else chest, _spec.accent.lightened(0.05 * (i % 2)))
			Specs.Extra.BARK:
				for side: float in [-1.0, 1.0]:
					_s.skin.ball(Vector3(side * 0.24, 0.70, 0.12), Vector3(0.19, 0.17, 0.21), chest, _spec.skin.darkened(0.14))
					_s.skin.stain(Vector3(side * 0.30, 0.84, 0.10), 0.20, Color(_spec.accent, 0.9))
				_s.skin.stain(Vector3(0, 0.88, -0.25), 0.26, Color(_spec.accent, 0.9))
			Specs.Extra.CLOUD:
				for i: int in 7:
					var turn: float = TAU * i / 7
					_s.skin.ball(Vector3(sin(turn) * 0.23, 0.84 + cos(turn) * 0.05, 0.27 + cos(turn) * 0.21), Vector3.ONE * 0.145, neck, _spec.belly)
			Specs.Extra.HOOD:
				var hood: Color = _spec.skin
				for side: float in [-1.0, 1.0]:
					var flap: RefCounted = _s.skin.ball(Vector3(side * 0.23, 0.86, 0.20), Vector3(0.24, 0.33, 0.10), _s.bone("spine_02"), hood, Basis(Vector3.BACK, side * 0.15))
					flap.set("belly", _spec.belly)
					flap.set("belly_side", Vector3(0, 0, 1))
					flap.set("belly_edge", 0.35)
			Specs.Extra.OWL:
				for i: int in 9:
					var turn: float = TAU * i / 9
					_s.skin.ball(Vector3(sin(turn) * 0.27, 1.02 - cos(turn) * 0.05, 0.13 + cos(turn) * 0.23), Vector3.ONE * 0.155, neck, _spec.belly)
				for tag: String in ["l", "r"]:
					var side: float = 1.0 if tag == "l" else -1.0
					_s.skin.ball(Vector3(side * 0.19, 0.17, 0.02), Vector3(0.14, 0.13, 0.15), _s.bone("leg_%s_shin" % tag), _spec.belly)
			Specs.Extra.TUSKS:
				# Má và cằm phồng kiểu hải mã.
				for side: float in [-1.0, 1.0]:
					_s.skin.ball(_s.on_head(side * 0.11, -0.10, 0.34), Vector3(0.155, 0.125, 0.14), skull, _spec.belly)
			Specs.Extra.CALDERA:
				_s.skin.limb(Vector3(0, 0.76, -0.16), Vector3(0, 0.90, -0.16), 0.34, 0.24, chest, _spec.skin.darkened(0.08))


# ── Mảnh rời ────────────────────────────────────────────────────────────────

func dress() -> void:
	_b.bone = _s.bone("horns")
	_horns()
	_b.bone = _s.bone("head")
	_ears()
	for extra: Specs.Extra in _spec.extras:
		_extra(extra)


## [param bends] lớn hơn 1 thì chia nhỏ từng đoạn cho đường cong mềm.
func _tube(points: Array[Vector3], radii: PackedFloat32Array, side: float, color: Color, tip: Color, sides: int = 7, bends: int = 1) -> void:
	var size: float = _s.head_size()
	var path: PackedVector3Array = []
	var thick: PackedFloat32Array = []
	var last: int = points.size() - 1
	for i: int in last + 1:
		for k: int in bends if i < last else 1:
			var t: float = float(k) / bends
			var spot: Vector3 = points[i]
			if k > 0:
				spot = points[i].cubic_interpolate(points[i + 1], points[maxi(i - 1, 0)], points[mini(i + 2, last)], t)
			path.append(_s.on_head(spot.x * side, spot.y, spot.z))
			thick.append((lerpf(radii[i], radii[i + 1], t) if k > 0 else radii[i]) * size)
	_b.tube(path, thick, color, tip, sides)


func _blade(root: Vector3, along: Vector3, face: Vector3, length: float, width: float, from: Color, to: Color, bend: float = 0.0, outline: Array[Vector2] = [Vector2(0, 0.3), Vector2(0.35, 1.0), Vector2(0.75, 0.7), Vector2(1, 0)]) -> void:
	var size: float = _s.head_size()
	var turn: Basis = _s.head_turn()
	_b.blade(from, to, _s.on_head(root.x, root.y, root.z), turn * along, turn * face, length * size, width * size, outline, 0.2, bend)


func _horns() -> void:
	var color: Color = _spec.horn_color
	var tip: Color = color.lightened(0.22)
	var size: float = _s.head_size()
	var turn: Basis = _s.head_turn()
	match _spec.horn:
		Specs.Horn.MUSHROOM:
			# Mũ nấm liền khối, trùm sâu xuống trán như mũ áo.
			var cap: Basis = turn * Basis.from_euler(Vector3(-0.10, 0, 0.10))
			var middle: Vector3 = _s.on_head(0, 0.30, -0.09)
			_b.ellipsoid(_spec.belly.lightened(0.45), middle - cap.y * 0.02, Vector3(0.45, 0.09, 0.44) * size, cap, 14, 3)
			_b.ellipsoid(color, middle + cap.y * 0.06, Vector3(0.56, 0.33, 0.54) * size, cap, 16, 6)
			for dot: Vector3 in [Vector3(0.05, 0.55, 0.85), Vector3(0.62, 0.65, 0.42), Vector3(-0.62, 0.6, 0.45), Vector3(-0.05, 1, 0.1), Vector3(-0.85, 0.45, -0.25), Vector3(0.8, 0.5, -0.4), Vector3(-0.1, 0.65, -0.8)]:
				var out: Vector3 = dot.normalized()
				_b.dome(Color("fff1e4"), middle + cap.y * 0.06 + cap * (out * Vector3(0.555, 0.325, 0.535)) * size, Vector3(0.10, 0.10, 0.02) * size, Sculptor.facing((cap * (out / Vector3(0.56, 0.33, 0.54))).normalized()), 8, 1)
			return
		Specs.Horn.MOON:
			# Vành trăng ôm đỉnh đầu, hai đầu nhọn chĩa lên.
			var path: Array[Vector3] = []
			var radii: PackedFloat32Array = []
			for i: int in 13:
				var a: float = lerpf(-1.0, 1.0, i / 12.0)
				path.append(Vector3(sin(a * 2.2) * 0.30, 0.68 - cos(a * 2.2) * 0.30, -0.06))
				radii.append(0.10 * (1.0 - a * a) + 0.003)
			_tube(path, radii, 1.0, color, color, 8)
			return
		Specs.Horn.SWIRL:
			# Mào như dải lụa xoắn vuốt ngược.
			for strand: int in 3:
				var path: Array[Vector3] = []
				var radii: PackedFloat32Array = []
				for i: int in 7:
					var t: float = i / 6.0
					var a: float = strand * TAU / 3 + t * 4.2
					path.append(Vector3(cos(a) * 0.075 * (1 - t * 0.6), 0.30 + t * 0.26 + sin(a) * 0.075 * (1 - t * 0.6), 0.04 - t * 0.62))
					radii.append(lerpf(0.075, 0.012, t))
				_tube(path, radii, 1.0, color.darkened(0.08 * strand), tip, 6)
			return
		Specs.Horn.CREST:
			for i: int in 4:
				_blade(Vector3(0, 0.31 - i * 0.03, 0.10 - i * 0.12), Vector3(0, 1, -0.9), Vector3.RIGHT, 0.36 - i * 0.03, 0.10, color.darkened(0.1), tip, 0.0)
			return
		Specs.Horn.CROWN:
			for i: int in 5:
				var lean: float = (i - 2) * 0.34
				_blade(Vector3(sin(lean) * 0.20, 0.29, -0.05), Vector3(sin(lean), cos(lean), -0.55), Vector3(0, 0.4, 1), 0.40 - absf(lean) * 0.16, 0.065, color.darkened(0.12), tip, 0.0, [Vector2(0, 1), Vector2(0.5, 0.6), Vector2(1, 0)])
			return
		Specs.Horn.PLUMES:
			# Ba lông mào dài cong vểnh ngược.
			for i: int in 3:
				var lean: float = (i - 1) * 0.42
				_blade(Vector3(lean * 0.12, 0.30, -0.06), Vector3(lean, 0.75, -0.75), Vector3(0, 1, 0.8), 0.72 - absf(lean) * 0.2, 0.085, _spec.accent, tip, 0.32, [Vector2(0, 0.25), Vector2(0.3, 0.55), Vector2(0.7, 1.0), Vector2(0.9, 0.7), Vector2(1, 0)])
			return
		Specs.Horn.BRISTLES:
			# Lông dựng xù mọi hướng như tích điện.
			for i: int in 13:
				var a: float = i * 2.4
				var out: float = 0.16 + 0.055 * i
				_blade(Vector3(cos(a) * out * 0.33, 0.28 - out * 0.10, -0.08 + sin(a) * out * 0.28), Vector3(cos(a) * out, 0.75, sin(a) * out - 0.15), Vector3(0, 0.3, 1), 0.44 - 0.012 * i, 0.055, color.darkened(0.06), _spec.accent if i % 3 == 0 else tip, 0.0, [Vector2(0, 1), Vector2(0.55, 0.65), Vector2(1, 0)])
			return
		Specs.Horn.VEIL:
			for i: int in 5:
				var lean: float = (i - 2) * 0.5
				_blade(Vector3(lean * 0.16, 0.31, -0.10), Vector3(lean * 0.8, 0.25, -1), Vector3(0, 1, 0.3), 0.58 - absf(lean) * 0.12, 0.07, color, tip, -0.45)
			return
	for side: float in [-1.0, 1.0]:
		match _spec.horn:
			Specs.Horn.ANTLER:
				_tube([Vector3(0.17, 0.26, -0.04), Vector3(0.22, 0.38, -0.06), Vector3(0.29, 0.50, -0.08), Vector3(0.27, 0.70, -0.10)], [0.066, 0.056, 0.048, 0.016], side, color, tip)
				_tube([Vector3(0.27, 0.46, -0.075), Vector3(0.40, 0.57, -0.06), Vector3(0.45, 0.67, -0.05)], [0.044, 0.036, 0.012], side, color, tip, 6)
				for leaf: Vector3 in [Vector3(0.46, 0.65, -0.05), Vector3(0.27, 0.68, -0.10)]:
					_blade(Vector3(side * leaf.x, leaf.y, leaf.z), Vector3(side * 0.9, 0.7, 0.15), Vector3(0, 0.8, 1), 0.27, 0.095, _spec.accent.darkened(0.12), _spec.accent.lightened(0.1))
			Specs.Horn.GREAT:
				_tube([Vector3(0.16, 0.25, -0.04), Vector3(0.30, 0.40, -0.10), Vector3(0.48, 0.55, -0.14), Vector3(0.55, 0.76, -0.12), Vector3(0.50, 0.93, -0.10)], [0.082, 0.072, 0.058, 0.042, 0.010], side, color, tip)
				_tube([Vector3(0.29, 0.39, -0.09), Vector3(0.24, 0.58, -0.04), Vector3(0.20, 0.72, 0.02)], [0.050, 0.038, 0.010], side, color, tip, 6)
				_tube([Vector3(0.47, 0.54, -0.14), Vector3(0.66, 0.60, -0.10), Vector3(0.76, 0.72, -0.06)], [0.048, 0.036, 0.010], side, color, tip, 6)
				_tube([Vector3(0.545, 0.74, -0.12), Vector3(0.66, 0.84, -0.12), Vector3(0.70, 0.95, -0.10)], [0.036, 0.026, 0.008], side, color, tip, 5)
				_blade(Vector3(side * 0.40, 0.50, -0.12), Vector3(side * 0.2, 1, 0.3), Vector3(0, 0, 1), 0.20, 0.08, _spec.accent.darkened(0.1), _spec.accent)
			Specs.Horn.NUB:
				_tube([Vector3(0.18, 0.24, -0.04), Vector3(0.23, 0.36, -0.06), Vector3(0.25, 0.43, -0.06)], [0.092, 0.084, 0.062], side, color, tip)
				if _spec.rig == Specs.Rig.FOREST:
					_b.ellipsoid(_spec.accent.lightened(0.12), _s.on_head(side * 0.25, 0.45, -0.06), Vector3.ONE * 0.105 * size, turn, 7, 4, 0.1, 3)
			Specs.Horn.CURL:
				var path: Array[Vector3] = [Vector3(0.16, 0.26, -0.04), Vector3(0.20, 0.44, -0.06)]
				var radii: PackedFloat32Array = [0.062, 0.056]
				for i: int in 9:
					var a: float = PI - i * 0.72
					var reach: float = 0.165 - i * 0.015
					path.append(Vector3(0.36 + cos(a) * reach, 0.52 + sin(a) * reach, -0.06))
					radii.append(0.052 - i * 0.0035)
				_tube(path, radii, side, color, _spec.accent.lightened(0.1), 6)
			Specs.Horn.SWEPT:
				_tube([Vector3(0.19, 0.22, -0.06), Vector3(0.29, 0.38, -0.18), Vector3(0.33, 0.50, -0.38), Vector3(0.28, 0.66, -0.58)], [0.095, 0.080, 0.052, 0.0], side, color, tip, 7, 3)
			Specs.Horn.BOLT:
				_tube([Vector3(0.16, 0.24, -0.04), Vector3(0.36, 0.44, -0.06), Vector3(0.24, 0.52, -0.08), Vector3(0.46, 0.84, -0.10)], [0.062, 0.062, 0.062, 0.0], side, color, tip, 4)
			Specs.Horn.TALL:
				_tube([Vector3(0.15, 0.25, -0.05), Vector3(0.19, 0.48, -0.09), Vector3(0.20, 0.74, -0.12), Vector3(0.17, 1.00, -0.13)], [0.074, 0.058, 0.040, 0.0], side, color, tip)
			Specs.Horn.DOWN:
				_tube([Vector3(0.18, 0.25, -0.05), Vector3(0.31, 0.40, -0.14), Vector3(0.43, 0.38, -0.30), Vector3(0.47, 0.20, -0.40), Vector3(0.40, 0.05, -0.38)], [0.082, 0.074, 0.060, 0.040, 0.0], side, color, tip, 7, 3)
			Specs.Horn.SHARD:
				var long: float = 1.0 if side > 0 else 0.62
				_b.gem(color, _s.on_head(side * 0.17, 0.22, -0.05), turn * Vector3(side * 0.55, 1, -0.2), 0.095 * size, 0.46 * size * long, 5)
				_b.gem(color.darkened(0.08), _s.on_head(side * 0.27, 0.20, -0.03), turn * Vector3(side * 1.3, 0.8, 0), 0.06 * size, 0.24 * size, 5)
			Specs.Horn.STUB:
				_tube([Vector3(0.20, 0.20, -0.06), Vector3(0.31, 0.36, -0.08), Vector3(0.33, 0.50, -0.06)], [0.125, 0.100, 0.055], side, color, color.lightened(0.1), 5)
			Specs.Horn.FLAT:
				var heavy: bool = _spec.rig == Specs.Rig.HEAVY
				_blade(Vector3(side * 0.20, 0.22, -0.06), Vector3(side, 0.22 if heavy else 0.55, -0.12), Vector3(0, 1, 0.7) if heavy else Vector3(0, 0.3, 1), 0.52 if heavy else 0.42, 0.15, color, tip, 0.18, [Vector2(0, 0.6), Vector2(0.45, 1.0), Vector2(0.85, 0.75), Vector2(1, 0.15)])
			Specs.Horn.CRYSTAL:
				_b.gem(color, _s.on_head(side * 0.17, 0.23, -0.05), turn * Vector3(side * 0.42, 1, -0.12), 0.092 * size, 0.50 * size)
				_b.gem(color.darkened(0.05), _s.on_head(side * 0.25, 0.26, -0.06), turn * Vector3(side * 1.1, 0.9, -0.1), 0.058 * size, 0.28 * size, 5)
			Specs.Horn.FIN:
				_blade(Vector3(side * 0.15, 0.26, -0.03), Vector3(side * 0.30, 0.85, -0.75), Vector3(side, 0, 0.35), 0.40, 0.12, color.darkened(0.08), tip)
			Specs.Horn.CORAL:
				_tube([Vector3(0.16, 0.24, -0.04), Vector3(0.24, 0.38, -0.05), Vector3(0.26, 0.53, -0.05), Vector3(0.20, 0.67, -0.05)], [0.078, 0.070, 0.056, 0.046], side, color, tip, 6)
				_tube([Vector3(0.24, 0.37, -0.05), Vector3(0.44, 0.46, -0.05), Vector3(0.54, 0.61, -0.05)], [0.060, 0.052, 0.044], side, color, tip, 6)
				_tube([Vector3(0.44, 0.46, -0.05), Vector3(0.62, 0.46, -0.05)], [0.046, 0.040], side, color, tip, 6)
				_tube([Vector3(0.26, 0.51, -0.05), Vector3(0.38, 0.62, -0.05), Vector3(0.38, 0.72, -0.05)], [0.046, 0.044, 0.038], side, color, tip, 6)
			Specs.Horn.BACK:
				_tube([Vector3(0.18, 0.23, -0.08), Vector3(0.26, 0.33, -0.22), Vector3(0.28, 0.35, -0.40)], [0.080, 0.058, 0.0], side, color, tip)


func _ears() -> void:
	var size: float = _s.head_size()
	var turn: Basis = _s.head_turn()
	for side: float in [-1.0, 1.0]:
		var root: Vector3 = Vector3(side * 0.35, 0.08, -0.06)
		var face: Vector3 = Vector3(side * 0.15, 0.25, 1)
		match _spec.ear:
			Specs.Ear.LEAF: _ear(root, Vector3(side, 0.40, -0.18), face, 0.34, 0.115)
			Specs.Ear.SWEPT: _ear(root, Vector3(side * 0.7, 0.35, -0.9), Vector3(side, 0.2, 0.7), 0.42, 0.085)
			Specs.Ear.LONG: _ear(root + Vector3(0, 0.08, 0), Vector3(side, -0.05, -0.25), face, 0.62, 0.135, -0.35)
			Specs.Ear.DROOP:
				_b.zone = 1.0
				_b.ellipsoid(_spec.skin.darkened(0.08), _s.on_head(side * 0.41, -0.02, -0.02), Vector3(0.065, 0.185, 0.125) * size, turn * Basis(Vector3.BACK, side * 0.35), 9, 5)
				_b.zone = 0.0
			Specs.Ear.TUFT:
				for i: int in 3:
					_b.zone = 1.0
					_blade(Vector3(side * 0.34, -0.08 + i * 0.1, 0.0), Vector3(side, 0.35 - i * 0.05, -0.3), face, 0.18, 0.065, _spec.skin.lightened(0.05), _spec.skin.lightened(0.2))
				_b.zone = 0.0
			Specs.Ear.DROP:
				_b.ellipsoid(_spec.wing, _s.on_head(side * 0.46, 0.06, -0.10), Vector3(0.17, 0.115, 0.045) * size, turn * Basis(Vector3.BACK, side * 0.45) * Basis(Vector3.UP, side * 0.5), 9, 5)
			Specs.Ear.FAN:
				_s.fan(_s.on_head(root.x, root.y, root.z), [turn * Vector3(side * 0.7, 0.75, -0.25), turn * Vector3(side, 0.28, -0.25), turn * Vector3(side, -0.18, -0.2), turn * Vector3(side * 0.7, -0.5, -0.1)], PackedFloat32Array([0.32 * size, 0.37 * size, 0.31 * size, 0.2 * size]), _spec.wing, _spec.skin, turn * face)


func _ear(root: Vector3, along: Vector3, face: Vector3, length: float, width: float, bend: float = 0.0) -> void:
	_b.zone = 1.0
	_blade(root, along, face, length, width, _spec.skin, _spec.skin.darkened(0.06), bend)
	_b.zone = 0.0
	_blade(root + face.normalized() * 0.02 + along.normalized() * 0.03, along, face, length * 0.72, width * 0.6, _spec.wing.lerp(Color("f3b9a4"), 0.3), _spec.wing, bend * 0.72)


func _extra(extra: Specs.Extra) -> void:
	var size: float = _s.head_size()
	var turn: Basis = _s.head_turn()
	match extra:
		Specs.Extra.MANE:
			for spot: Vector3 in [Vector3(0.3, 1, 0.4), Vector3(-0.5, 1, 0.1), Vector3(0.9, 0.7, -0.2), Vector3(-0.9, 0.6, 0.3), Vector3(0.1, 1, -0.7), Vector3(-0.6, 1, -0.8)]:
				_b.bone = _s.bone("chest")
				_s.dot(Vector3(0, 0.70, 0.02), spot, 0.034, Color("fbf6e6"))
			for side: float in [-1.0, 1.0]:
				_b.ellipsoid(_spec.accent.lightened(0.08), _s.on_head(side * 0.10, 0.33, -0.06), Vector3(0.15, 0.10, 0.16) * size, turn, 7, 4, 0.08, 5)
		Specs.Extra.GILLS:
			# Viền xếp nếp như mang nấm quanh cổ và ba tai nấm trên vai.
			_b.bone = _s.bone("neck_01")
			for i: int in 12:
				var a: float = TAU * i / 12
				var out: Vector3 = Vector3(sin(a), -0.30 + 0.35 * cos(a) * -1.0, cos(a)).normalized()
				_b.blade(_spec.belly, _spec.belly.lightened(0.3), Vector3(0, 0.90, 0.29) + Vector3(out.x, 0, out.z) * 0.17, out, Vector3.UP, 0.18, 0.075, [Vector2(0, 0.7), Vector2(0.7, 1.0), Vector2(1, 0.6)])
			_b.bone = _s.bone("chest")
			for spot: Vector4 in [Vector4(0.23, 0.82, 0.04, 1.0), Vector4(-0.20, 0.84, -0.02, 0.85), Vector4(0.12, 0.88, -0.18, 0.7)]:
				var at: Vector3 = Vector3(spot.x, spot.y, spot.z)
				_b.tube([at - Vector3(0, 0.05, 0), at + Vector3(spot.x * 0.2, 0.06, 0)], [0.045 * spot.w, 0.035 * spot.w], Color("f7e6da"), Color("f7e6da"), 6)
				_b.ellipsoid(_spec.horn_color, at + Vector3(spot.x * 0.2, 0.08, 0), Vector3(0.12, 0.07, 0.12) * spot.w, Basis.IDENTITY, 9, 4)
		Specs.Extra.BARK:
			_b.bone = _s.bone("chest")
			for i: int in 4:
				var side: float = 1.0 if i % 2 == 0 else -1.0
				_b.rock(_spec.skin.darkened(0.22), _s.on_skin(Vector3(0, 0.60, -0.06 - 0.16 * (i / 2)), Vector3(side * 0.75, 1, 0)), Vector3(0.15, 0.07, 0.13), i * 5 + 3, i)
			_b.bone = _s.bone("pelvis")
			_b.rock(_spec.skin.darkened(0.18), _s.on_skin(Vector3(0, 0.55, -0.42), Vector3(0, 1, -0.2)), Vector3(0.16, 0.07, 0.15), 31, 1.0)
		Specs.Extra.BEARD:
			for i: int in 5:
				var x: float = (i - 2) * 0.075
				_tube([Vector3(x, -0.24, 0.27), Vector3(x * 1.3, -0.38, 0.28), Vector3(x * 1.7 + 0.02, -0.54 + absf(x) * 0.8, 0.22)], [0.040, 0.030, 0.0], 1.0, _spec.horn_color, _spec.horn_color.lightened(0.25), 5)
		Specs.Extra.FLAME_CREST:
			_b.bone = _s.bone("horns")
			for i: int in 5:
				var back: float = i * 0.10
				_tube([Vector3(0, 0.26 - i * 0.02, 0.14 - back), Vector3(0, 0.40 - i * 0.02, 0.10 - back * 1.2), Vector3(0, 0.62 - absf(i - 1.5) * 0.06, -0.10 - back * 1.5)], [0.075, 0.066, 0.0], 1.0, Color("e8662c"), Color("f8c060"), 6)
		Specs.Extra.PAULDRONS:
			_b.bone = _s.bone("chest")
			for side: float in [-1.0, 1.0]:
				for i: int in 2:
					var out: Vector3 = Vector3(side, 0.55 - i * 0.5, 0.35).normalized()
					_b.gem(_spec.accent.lightened(0.06 * i), _s.on_skin(Vector3(0, 0.58, 0.08), out) - out * 0.05, out + Vector3(0, 0.2, -0.9), 0.10, 0.30, 4)
		Specs.Extra.HALO:
			# Các múi mào sau gáy thành vầng mặt trời.
			_b.bone = _s.bone("horns")
			for i: int in 9:
				var lean: float = (i - 4) * 0.40
				_blade(Vector3(sin(lean) * 0.30, 0.02 + cos(lean) * 0.26, -0.16), Vector3(sin(lean), cos(lean), -0.10), Vector3(0, 0.1, 1), 0.34 if i % 2 == 0 else 0.24, 0.085, _spec.accent, _spec.mark_color.lightened(0.15), 0.0, [Vector2(0, 0.8), Vector2(0.35, 1), Vector2(1, 0)])
		Specs.Extra.MOSS:
			for i: int in 5:
				_b.bone = _s.bone("chest" if i < 3 else "pelvis")
				_b.ellipsoid(_spec.mark_color.lightened(0.05 * (i % 2)), _s.on_skin(Vector3(0, 0.58, 0.05 - i * 0.12), Vector3(0.75 if i % 2 == 0 else -0.8, 1, 0)), Vector3(0.10, 0.045, 0.09), Basis.IDENTITY, 7, 4, 0.05, i)
		Specs.Extra.SHARDS:
			# Chùm tinh thể mọc lệch: vai trái cao, vai phải thấp.
			for shard: Array in [[0.55, 0.12, 0.44, 0.095], [0.25, 0.02, 0.56, 0.11], [0.95, 0.04, 0.32, 0.075], [-0.55, -0.12, 0.34, 0.085], [-0.15, -0.22, 0.42, 0.09], [0.3, -0.36, 0.30, 0.08], [-0.4, -0.46, 0.22, 0.065], [0.05, -0.56, 0.20, 0.06]]:
				var lean: float = shard[0]
				var z: float = shard[1]
				_b.bone = _s.bone("chest" if z > -0.2 else "pelvis")
				var out: Vector3 = Vector3(lean, 1, z * 0.6).normalized()
				_b.gem(_spec.accent.darkened(absf(lean) * 0.12), _s.on_skin(Vector3(0, 0.56, z), out) - out * 0.06, out, shard[3] as float, shard[2] as float, 5)
		Specs.Extra.CALDERA:
			_b.bone = _s.bone("chest")
			var mouth: Vector3 = Vector3(0, 1.11, -0.16)
			_b.dome(_spec.mark_color, mouth + Vector3(0, 0.005, 0), Vector3(0.17, 0.17, 0.02), Basis(Vector3.RIGHT, Vector3.BACK, Vector3.UP) * Basis.FLIP_X, 10, 1)
			for i: int in 8:
				var a: float = TAU * i / 8
				_b.rock(_spec.accent.darkened(0.05 * (i % 3)), mouth + Vector3(cos(a) * 0.20, -0.02, sin(a) * 0.20), Vector3(0.11, 0.085, 0.11), i * 3 + 2, a)
			for i: int in 5:
				var a: float = i * 1.35 + 0.4
				var way: Vector3 = Vector3(cos(a), 0, sin(a))
				_b.tube([mouth + way * 0.20 + Vector3(0, 0.02, 0), _s.on_skin(mouth + way * 0.1 - Vector3(0, 0.22, 0), way + Vector3(0, 0.3, 0)), _s.on_skin(mouth + way * 0.1 - Vector3(0, 0.42, 0), way + Vector3(0, 0.2, 0))], [0.040, 0.034, 0.010], _spec.mark_color, _spec.mark_color.darkened(0.1), 5)
		Specs.Extra.PEAKS:
			for peak: Array in [[0.0, 0.14, 0.44, 0.12], [0.62, 0.10, 0.34, 0.10], [-0.62, 0.10, 0.34, 0.10], [0.0, -0.10, 0.58, 0.13], [0.55, -0.16, 0.30, 0.09], [-0.55, -0.16, 0.30, 0.09], [0.0, -0.36, 0.38, 0.11], [0.0, -0.56, 0.22, 0.08]]:
				var lean: float = peak[0]
				var z: float = peak[1]
				_b.bone = _s.bone("chest" if z > -0.2 else "pelvis")
				var out: Vector3 = Vector3(lean, 1, -0.05).normalized()
				_b.gem(_spec.horn_color.darkened(absf(lean) * 0.10), _s.on_skin(Vector3(0, 0.56, z), out) - out * 0.07, Vector3(lean * 0.5, 1, -0.1), peak[3] as float, peak[2] as float, 5)
		Specs.Extra.WHISKERS:
			for side: float in [-1.0, 1.0]:
				_tube([Vector3(0.17, -0.12, 0.42), Vector3(0.40, -0.10, 0.44), Vector3(0.60, -0.30, 0.34), Vector3(0.84, -0.22, 0.20)], [0.034, 0.028, 0.020, 0.0], side, _spec.belly, _spec.belly.lightened(0.2), 4, 4)
		Specs.Extra.TASSELS:
			for side: float in [-1.0, 1.0]:
				_tube([Vector3(0.32, 0.14, -0.10), Vector3(0.48, 0.20, -0.16), Vector3(0.60, 0.02, -0.20), Vector3(0.58, -0.30, -0.20), Vector3(0.66, -0.58, -0.16)], [0.050, 0.046, 0.042, 0.038, 0.030], side, _spec.accent, _spec.belly, 6, 3)
				for i: int in 3:
					_blade(Vector3(side * 0.66, -0.56, -0.16), Vector3(side * (i - 1) * 0.4, -1, 0), Vector3(0, 0, 1), 0.24, 0.05, _spec.belly, _spec.mark_color)
				_b.dome(_spec.mark_color, _s.on_head(side * 0.34, 0.15, -0.04), Vector3(0.05, 0.05, 0.03) * size, Sculptor.facing(turn * Vector3(side, 0.3, 0.5).normalized()), 7, 1)
		Specs.Extra.HOOD:
			_b.bone = _s.bone("spine_02")
			for side: float in [-1.0, 1.0]:
				var spot: Vector3 = _s.on_skin(Vector3(side * 0.25, 0.92, 0.2), Vector3(side * 0.12, 0, 1))
				_b.dome(_spec.belly.lightened(0.28), spot, Vector3(0.055, 0.085, 0.014), Sculptor.facing(Vector3(side * 0.2, 0, 1).normalized()), 8, 1)
		Specs.Extra.RUFF:
			_b.bone = _s.bone("neck_01")
			for i: int in 14:
				var a: float = TAU * i / 14
				var out: Vector3 = Vector3(sin(a), -0.9 if i % 2 == 0 else -0.5, cos(a))
				_b.zone = 1.0
				_b.blade(_spec.skin.lightened(0.05), _spec.belly, Vector3(sin(a) * 0.19, 1.02, 0.13 + cos(a) * 0.18), out, Vector3(sin(a), 1, cos(a)), 0.24, 0.07)
			_b.zone = 0.0
		Specs.Extra.OWL:
			_b.bone = _s.bone("horns")
			for i: int in 5:
				var lean: float = (i - 2) * 0.35
				_blade(Vector3(sin(lean) * 0.12, 0.31, -0.02), Vector3(sin(lean), cos(lean), -0.3), Vector3(0, 0.3, 1), 0.24 - absf(lean) * 0.08, 0.075, _spec.belly, _spec.horn_color)
		Specs.Extra.SUN:
			# Vòng lông quanh mặt như tia mặt trời.
			for i: int in 18:
				var a: float = TAU * i / 18
				if absf(angle_difference(a, PI)) < 0.45:
					continue
				var long: bool = i % 2 == 0
				_blade(Vector3(sin(a) * 0.33, 0.02 + cos(a) * 0.30, -0.05 - (0.0 if long else 0.03)), Vector3(sin(a), cos(a), -0.12), Vector3(0, 0.05, 1), 0.36 if long else 0.27, 0.10, _spec.horn_color.darkened(0.12) if long else _spec.wing, _spec.belly, 0.0, [Vector2(0, 0.7), Vector2(0.45, 1), Vector2(1, 0)])
		Specs.Extra.CORAL:
			_b.bone = _s.bone("chest")
			for side: float in [-1.0, 1.0]:
				var root: Vector3 = _s.on_skin(Vector3(0, 0.58, 0.02), Vector3(side * 0.9, 1, 0))
				_b.tube([root - Vector3(side * 0.03, 0.04, 0), root + Vector3(side * 0.06, 0.13, 0), root + Vector3(side * 0.04, 0.25, 0)], [0.050, 0.042, 0.034], _spec.horn_color, _spec.horn_color.lightened(0.2), 6)
				_b.tube([root + Vector3(side * 0.05, 0.10, 0), root + Vector3(side * 0.18, 0.17, 0.02)], [0.036, 0.032], _spec.horn_color, _spec.horn_color.lightened(0.2), 6)
				_b.tube([root + Vector3(side * 0.03, 0.08, 0), root + Vector3(side * 0.02, 0.18, -0.13)], [0.034, 0.030], _spec.horn_color, _spec.horn_color.lightened(0.2), 6)
		Specs.Extra.SURF:
			# Bờm cuộn như đầu ngọn sóng: chạy từ trán xuống gáy, ngọn trắng cuốn về trước.
			for i: int in 4:
				var root: Vector3 = [Vector3(0, 0.27, 0.06), Vector3(0, 0.24, -0.16), Vector3(0, 0.02, -0.33), Vector3(0, -0.24, -0.40)][i]
				var big: float = [1.0, 1.05, 0.9, 0.72][i]
				_b.bone = _s.bone("horns" if i < 2 else "head")
				var path: Array[Vector3] = [root]
				var radii: PackedFloat32Array = [0.150 * big]
				for k: int in 7:
					var a: float = -0.5 + k * 0.72
					var reach: float = (0.20 - k * 0.018) * big
					path.append(root + Vector3(0, 0.22 * big, -0.12) + Vector3(0, sin(PI - a) * reach, cos(PI - a) * reach) + Vector3(0, 0, 0.06))
					radii.append((0.140 - k * 0.017) * big)
				_tube(path, radii, 1.0, _spec.skin.lightened(0.1), _spec.mark_color.lightened(0.4), 7)
		Specs.Extra.TUSKS:
			for side: float in [-1.0, 1.0]:
				_tube([Vector3(0.095, -0.17, 0.43), Vector3(0.105, -0.27, 0.46), Vector3(0.09, -0.36, 0.45)], [0.036, 0.030, 0.006], side, Color("fff8ea"), Color("fff8ea"), 6)
		Specs.Extra.LANTERN:
			_b.bone = _s.bone("horns")
			_tube([Vector3(0, 0.30, 0.14), Vector3(0, 0.50, 0.20), Vector3(0, 0.58, 0.40), Vector3(0, 0.50, 0.58), Vector3(0, 0.40, 0.63)], [0.040, 0.030, 0.026, 0.022, 0.018], 1.0, _spec.skin.lightened(0.12), _spec.horn_color, 5, 3)
			_b.ellipsoid(Color("ffd66b"), _s.on_head(0, 0.33, 0.64), Vector3.ONE * 0.095 * size, Basis.IDENTITY, 10, 6)
			_b.ellipsoid(_spec.horn_color, _s.on_head(0, 0.41, 0.63), Vector3(0.06, 0.04, 0.06) * size, Basis.IDENTITY, 7, 3)
