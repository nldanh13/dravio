extends RefCounted
## Chín công trình P1 và Học viện, dựng theo ảnh chân dung trong assets/skins. Cạnh lớn nhất vừa ô đất, mặt trước nhìn về +Z.
## Camera đảo nhìn từ phía -X, +Z nên chi tiết dồn vào mặt trước, sườn trái và mái.

const Builder := preload("model_builder.gd")

const PLASTER: Color = Color("f0dcb4")
const TIMBER: Color = Color("a06a3c")
const TIMBER_DARK: Color = Color("7d4f2c")
const PLANK: Color = Color("b98352")
const STONE: Color = Color("b0a695")
const ROCK: Color = Color("9ea3a3")
const TEAL: Color = Color("3f9a92")
const TEAL_LIGHT: Color = Color("63b5a8")
const STRAW: Color = Color("e6bf62")
const GLASS: Color = Color("9ed4e8")
const LEAF: Color = Color("6fa544")
const MOSS: Color = Color("86ad4c")
const DIRT: Color = Color("cdae7b")
const GRASS: Color = Color("8ba262")
const IRON: Color = Color("5f5a58")
const GLOW: Color = Color("ffd777")
const HONEY: Color = Color("e9b44c")

var _m: Builder
var _random: RandomNumberGenerator = RandomNumberGenerator.new()


func build(id: String) -> Builder:
	_m = Builder.new()
	_random.seed = id.hash()
	match id:
		"BLD_001": _main_hall()
		"BLD_003": _nest()
		"BLD_004": _farm()
		"BLD_005": _lumber_mill()
		"BLD_006": _quarry()
		"BLD_007": _gold_mine()
		"BLD_008": _warehouse()
		"BLD_009": _academy()
		"BLD_010": _crystal_mine()
		"BLD_011": _crystal_vault()
	_m.shade_corners(0.9)
	return _m


# ── Công trình ──────────────────────────────────────────────────────────────

func _main_hall() -> void:
	_plot(2.42)
	_path(1.35, 2.35, 0.62)
	var at: Vector3 = Vector3(0.1, 0, -0.35)
	_house(at, Vector3(3.3, 1.75, 2.7), 1.75, TEAL, TEAL.darkened(0.12), 6, 6)
	_gable_timber(at + Vector3(0, 2.1, 1.35), 3.3, 1.75)
	_door(at + Vector3(0.45, 0.35, 1.38), 0.95, 1.4, TIMBER_DARK)
	_window(at + Vector3(-0.85, 1.0, 1.38), 0.72, 0.68, true)
	_window(at + Vector3(-1.68, 1.0, 0.55), 0.62, 0.62, true, -90.0)
	_window(at + Vector3(-1.68, 1.0, -0.6), 0.62, 0.62, false, -90.0)
	_m.log_piece(TIMBER, TIMBER, at + Vector3(0, 2.62, 1.40), at + Vector3(0, 2.62, 1.47), 0.30, 12)
	_m.log_piece(GLASS, GLASS, at + Vector3(0, 2.62, 1.42), at + Vector3(0, 2.62, 1.50), 0.22, 12)
	_m.box(TIMBER, Vector3(0.05, 0.46, 0.04), at + Vector3(0, 2.39, 1.50), Vector3.ZERO, 0)
	_m.box(TIMBER, Vector3(0.46, 0.05, 0.04), at + Vector3(0, 2.595, 1.50), Vector3.ZERO, 0)
	for step: int in 2:
		_m.box(STONE.lightened(0.08 * step), Vector3(1.35 - step * 0.2, 0.14, 0.42), at + Vector3(0.45, step * 0.13, 1.85 - step * 0.24), Vector3.ZERO, 0.03 if step == 1 else 0.0)
	_chimney(at + Vector3(-1.0, 2.35, -0.55), 0.5, 1.75)
	# Cột cờ của đảo.
	var flag: Vector3 = Vector3(1.95, 0, 1.7)
	_m.log_piece(TIMBER, TIMBER, flag, flag + Vector3(0, 3.0, 0), 0.055, 7, 0.04)
	_m.ellipsoid(HONEY, flag + Vector3(0, 3.05, 0), Vector3.ONE * 0.09, Basis.IDENTITY, 6, 4)
	_m.slab(HONEY, PackedVector2Array([Vector2(0, 0), Vector2(0.45, 0.05), Vector2(0.86, -0.02), Vector2(0.68, -0.24), Vector2(0.86, -0.5), Vector2(0.45, -0.44), Vector2(0, -0.5)]), 0.04, flag + Vector3(0.05, 2.9, 0), Vector3(0, -35, 0))
	_lantern(at + Vector3(1.25, 1.45, 1.42))
	_bush(Vector3(1.6, 0, 1.4), 0.3, true)
	_barrel(Vector3(-1.75, 0, 1.45), 0.24, 0.5)


func _nest() -> void:
	_plot(1.45)
	# Vỏ ốc xoắn làm mái, thu dần và nghiêng lên phía trái.
	var shell: Color = Color("ee9a84")
	var hut: Vector3 = Vector3(0.3, 0, -0.5)
	_m.log_piece(STONE, STONE, hut, hut + Vector3(0, 0.22, 0), 0.86, 14)
	_m.log_piece(PLASTER, PLASTER, hut + Vector3(0, 0.2, 0), hut + Vector3(0, 0.85, 0), 0.78, 14, 0.74)
	var spot: Vector3 = hut + Vector3(0.0, 0.98, 0)
	var size: float = 0.98
	var lean: Vector3 = Vector3(-0.32, 0.8, -0.12).normalized()
	var tilt: Basis = Basis(Quaternion(Vector3.UP, lean))
	for whorl: int in 5:
		var tone: Color = shell.lightened(0.10 * whorl)
		_m.ellipsoid(tone, spot, Vector3(size, size * 0.46, size), tilt, 16, 6)
		for knob: int in 9:
			var angle: float = TAU * knob / 9 + whorl * 0.35
			var out: Vector3 = tilt * Vector3(cos(angle), 0.05, sin(angle))
			if whorl < 4 and out.y > -0.5:
				_m.tube([spot + out * size * 0.92, spot + out * size * 1.13 + Vector3(0, 0.05, 0)], [size * 0.13, 0.0], tone.lightened(0.18), Color("fbe0cf"), 5)
		spot += lean * size * 0.44
		size *= 0.70
	_m.tube([spot - lean * 0.05, spot + lean * 0.26], [size * 0.9, 0.0], Color("fbd9c6"), Color("fff0e2"), 8)
	_door(hut + Vector3(-0.05, 0.12, 0.78), 0.5, 0.68, TIMBER_DARK, TEAL)
	_m.box(TEAL, Vector3(0.55, 0.09, 0.42), hut + Vector3(-0.24, 0.9, 0.92), Vector3(8, 0, 30), 0.02)
	_m.box(TEAL, Vector3(0.55, 0.09, 0.42), hut + Vector3(0.14, 0.9, 0.92), Vector3(8, 0, -30), 0.02)
	# Ổ rơm phía trước, chỗ đặt trứng.
	_straw_ring(Vector3(-0.5, 0.0, 0.62), 0.62)


func _straw_ring(middle: Vector3, radius: float) -> void:
	_m.log_piece(STRAW.darkened(0.2), STRAW.lightened(0.12), middle, middle + Vector3(0, 0.12, 0), radius * 0.9, 14)
	for layer: int in 3:
		var count: int = 15
		for i: int in count:
			var angle: float = TAU * (i + layer * 0.5) / count
			var ring: float = radius * [1.0, 1.06, 0.98][layer]
			var center: Vector3 = middle + Vector3(cos(angle) * ring, 0.07 + layer * 0.095, sin(angle) * ring)
			var along: Vector3 = Vector3(-sin(angle), _random.randf_range(-0.22, 0.22), cos(angle)).normalized() * radius * 0.30
			var tone: Color = [STRAW, STRAW.darkened(0.16), PLANK, STRAW.lightened(0.15)][_random.randi() % 4]
			_m.log_piece(tone, tone.lightened(0.15), center - along, center + along, 0.075, 5)


func _farm() -> void:
	_plot(1.45, Color("a9b765"))
	# Quầy nông sản mái vải sọc.
	var stall: Vector3 = Vector3(-0.35, 0, -0.72)
	_m.box(PLANK, Vector3(1.25, 0.46, 0.62), stall, Vector3.ZERO, 0.03)
	_m.box(TIMBER, Vector3(1.38, 0.08, 0.78), stall + Vector3(0, 0.46, 0), Vector3.ZERO, 0.02)
	for x: float in [-0.6, 0.6]:
		for z: float in [-0.3, 0.32]:
			_m.box(TIMBER, Vector3(0.09, 1.32 if z < 0 else 1.18, 0.09), stall + Vector3(x, 0, z), Vector3.ZERO, 0.015)
	_m.box(PLANK.darkened(0.15), Vector3(1.2, 0.72, 0.05), stall + Vector3(0, 0.5, -0.3), Vector3.ZERO, 0)
	for stripe: int in 6:
		var tone: Color = TEAL_LIGHT if stripe % 2 == 0 else Color("fbf3e0")
		_m.box(tone, Vector3(0.245, 0.055, 1.0), stall + Vector3(-0.61 + stripe * 0.245, 1.28, 0.06), Vector3(16, 0, 0), 0)
		_m.box(tone, Vector3(0.245, 0.17, 0.05), stall + Vector3(-0.61 + stripe * 0.245, 0.99, 0.55), Vector3.ZERO, 0)
	for i: int in 5:
		_m.ellipsoid([Color("e2574a"), Color("f2a93b"), Color("8cbf4d")][i % 3] as Color, stall + Vector3(-0.48 + i * 0.24, 0.62, 0.12), Vector3.ONE * 0.11, Basis.IDENTITY, 7, 4)
	# Ba luống cây.
	for row: int in 3:
		var z: float = -0.02 + row * 0.42
		_m.box(Color("8a5e3f"), Vector3(1.9, 0.14, 0.3), Vector3(0.12, 0.02, z), Vector3.ZERO, 0.05)
		for k: int in 5:
			var spot: Vector3 = Vector3(-0.66 + k * 0.39, 0.15, z)
			for leaf: int in 2:
				var angle: float = PI * leaf + k + row * 0.8
				_m.blade(LEAF.darkened(0.08), LEAF.lightened(0.18), spot, Vector3(cos(angle) * 0.7, 1, sin(angle) * 0.7), Vector3(-cos(angle), 0.8, -sin(angle)), 0.28, 0.1, [Vector2(0, 0.3), Vector2(0.5, 1.0), Vector2(1, 0)])
			_m.ellipsoid([Color("e2574a"), Color("f0b93e"), Color("e98bb0")][row] as Color, spot + Vector3(0, 0.2, 0), Vector3.ONE * 0.088, Basis.IDENTITY, 6, 4)
	_fence(Vector3(-1.2, 0, -0.3), Vector3(-1.2, 0, 1.2), 4)
	_fence(Vector3(-1.2, 0, 1.2), Vector3(1.2, 0, 1.2), 6)
	_barrel(Vector3(0.72, 0, -0.75), 0.23, 0.5)
	_m.ellipsoid(STRAW, Vector3(1.05, 0.2, -0.35), Vector3(0.24, 0.24, 0.24), Basis.IDENTITY, 8, 5, 0.05, 3)


func _lumber_mill() -> void:
	_plot(1.45)
	var at: Vector3 = Vector3(0.22, 0, -0.35)
	# Lán trống phía trước, vách ván phía sau.
	_m.box(STONE, Vector3(1.85, 0.16, 1.5), at, Vector3.ZERO, 0.04)
	_m.box(PLANK, Vector3(1.62, 1.0, 0.08), at + Vector3(0, 0.15, -0.62), Vector3.ZERO, 0)
	for i: int in 6:
		_m.box(TIMBER_DARK, Vector3(0.025, 1.0, 0.02), at + Vector3(-0.68 + i * 0.27, 0.15, -0.57), Vector3.ZERO, 0)
	_m.box(PLANK, Vector3(0.08, 0.62, 1.2), at + Vector3(0.78, 0.15, 0), Vector3.ZERO, 0)
	for x: float in [-0.78, 0.78]:
		for z: float in [-0.6, 0.62]:
			_m.box(TIMBER, Vector3(0.15, 1.05, 0.15), at + Vector3(x, 0.12, z), Vector3.ZERO, 0.025)
			_m.box(TIMBER, Vector3(0.09, 0.42, 0.09), at + Vector3(x * 0.83, 0.82, z), Vector3(0, 0, 40 * signf(x)), 0.015)
	_m.box(TIMBER, Vector3(1.8, 0.13, 0.13), at + Vector3(0, 1.1, 0.62), Vector3.ZERO, 0.02)
	_roof(at + Vector3(0, 1.15, 0), 1.62, 1.35, 0.82, Color("d9674a"), TIMBER, 5, 6)
	_m.box(TIMBER, Vector3(0.1, 0.7, 0.08), at + Vector3(0, 1.2, 0.68), Vector3.ZERO, 0.015)
	_chimney(at + Vector3(0.42, 1.45, -0.35), 0.26, 0.75)
	# Bàn cưa có lưỡi cưa tròn và khúc gỗ đang xẻ.
	_m.box(TIMBER, Vector3(0.95, 0.08, 0.42), at + Vector3(0, 0.52, 0.12), Vector3.ZERO, 0.015)
	for x: float in [-0.38, 0.38]:
		_m.box(TIMBER_DARK, Vector3(0.08, 0.4, 0.34), at + Vector3(x, 0.14, 0.12), Vector3.ZERO, 0)
	_m.log_piece(Color("d5dadb"), Color("e6ebec"), at + Vector3(0.05, 0.64, 0.14), at + Vector3(0.05, 0.64, 0.17), 0.22, 14)
	_log(at + Vector3(-0.42, 0.68, 0.0), at + Vector3(0.0, 0.68, 0.0), 0.09)
	# Đống gỗ tròn bên trái, nơi camera nhìn thấy rõ nhất.
	for row: int in 3:
		for k: int in 3 - row:
			var z: float = -0.62 + k * 0.33 + row * 0.165
			_log(Vector3(-1.2, 0.18 + row * 0.28, z), Vector3(-0.72, 0.18 + row * 0.28, z), 0.16)
	# Gốc cây có rìu.
	var stump: Vector3 = Vector3(-0.72, 0, 0.92)
	_m.log_piece(TIMBER, STRAW.lightened(0.25), stump, stump + Vector3(0, 0.3, 0), 0.25, 10, 0.21)
	_m.log_piece(PLANK, PLANK, stump + Vector3(0.02, 0.33, 0), stump + Vector3(0.36, 0.72, 0.08), 0.03, 6)
	_m.box(IRON.lightened(0.35), Vector3(0.09, 0.22, 0.05), stump + Vector3(0.02, 0.25, 0), Vector3(0, 0, 45), 0.01)
	for i: int in 3:
		_m.box(STRAW.lightened(0.15 - i * 0.07), Vector3(0.95, 0.06, 0.2), Vector3(0.55, 0.02 + i * 0.065, 0.95), Vector3(0, 6 - i * 7, 0), 0.01)


func _quarry() -> void:
	_plot(1.45, DIRT.lerp(ROCK, 0.35))
	_rocks(ROCK, [Vector4(-0.35, 0.40, -0.62, 0.78), Vector4(0.5, 0.52, -0.6, 0.92), Vector4(0.95, 0.24, -0.02, 0.45), Vector4(-0.98, 0.2, -0.2, 0.42), Vector4(0.1, 0.95, -0.72, 0.58)])
	_mine_mouth(Vector3(0.05, 0, 0.1), ROCK, 0.72, 0.82, TIMBER)
	_cart(Vector3(0.05, 0, 0.72), ROCK.lightened(0.12), false)
	_ferns(Vector3(-0.35, 1.02, -0.5), 0.42)
	_ferns(Vector3(0.62, 1.3, -0.5), 0.46)
	# Cần kéo thùng đá.
	var crane: Vector3 = Vector3(-0.95, 0, 0.55)
	_m.box(TIMBER, Vector3(0.13, 1.5, 0.13), crane, Vector3.ZERO, 0.02)
	_m.box(TIMBER, Vector3(0.11, 0.11, 1.0), crane + Vector3(0, 1.38, 0.24), Vector3(-10, 0, 0), 0.02)
	_m.box(TIMBER, Vector3(0.08, 0.62, 0.08), crane + Vector3(0, 0.92, 0.04), Vector3(38, 0, 0), 0.015)
	_m.log_piece(STRAW, STRAW, crane + Vector3(0, 1.44, 0.64), crane + Vector3(0, 0.72, 0.64), 0.016, 5)
	_barrel(crane + Vector3(0, 0.4, 0.64), 0.15, 0.3)
	# Đá đã đẽo.
	for block: Vector4 in [Vector4(0.8, 0, 0.72, 8), Vector4(1.1, 0, 0.7, -6), Vector4(0.95, 0.24, 0.71, 20)]:
		_m.box(ROCK.lightened(0.2), Vector3(0.28, 0.24, 0.3), Vector3(block.x, block.y, block.z), Vector3(0, block.w, 0), 0.04)


func _gold_mine() -> void:
	_plot(1.45)
	var ore: Color = Color("c9a25c")
	_rocks(ore, [Vector4(-0.3, 0.42, -0.6, 0.86), Vector4(0.52, 0.45, -0.55, 0.85), Vector4(0.1, 0.98, -0.68, 0.66), Vector4(-1.0, 0.2, -0.15, 0.4), Vector4(1.02, 0.2, 0.1, 0.38)])
	for nugget: Vector4 in [Vector4(-0.82, 0.72, -0.08, 0.13), Vector4(-0.45, 1.28, -0.22, 0.12), Vector4(-0.95, 0.42, 0.18, 0.10), Vector4(0.12, 1.58, -0.38, 0.13), Vector4(0.62, 1.16, 0.0, 0.12), Vector4(-0.62, 1.05, -0.35, 0.10)]:
		_m.rock(Color("ffcf3f"), Vector3(nugget.x, nugget.y, nugget.z), Vector3.ONE * nugget.w, int(nugget.x * 100) + 200)
	_mine_mouth(Vector3(0.08, 0, 0.16), ore, 0.74, 0.84, TIMBER)
	_lantern(Vector3(-0.42, 0.92, 0.42))
	_cart(Vector3(0.08, 0, 0.8), Color("ffcf3f"), true)
	# Máng đãi vàng.
	var flume: Vector3 = Vector3(-0.95, 0, 0.62)
	for z: float in [-0.35, 0.3]:
		_m.box(TIMBER_DARK, Vector3(0.36, 0.62 if z < 0 else 0.34, 0.08), flume + Vector3(0, 0, z), Vector3.ZERO, 0.015)
	_m.box(PLANK, Vector3(0.36, 0.06, 1.05), flume + Vector3(0, 0.46, 0), Vector3(22, 0, 0), 0.01)
	_m.box(Color("7cc7de"), Vector3(0.24, 0.05, 1.04), flume + Vector3(0, 0.5, 0), Vector3(22, 0, 0), 0.01)
	for x: float in [-0.17, 0.17]:
		_m.box(TIMBER, Vector3(0.05, 0.14, 1.05), flume + Vector3(x, 0.47, 0), Vector3(22, 0, 0), 0.01)
	_m.rock(Color("ffcf3f"), Vector3(-0.5, 0.06, 0.95), Vector3.ONE * 0.12, 31)
	_m.rock(Color("ffcf3f"), Vector3(0.75, 0.06, 0.88), Vector3.ONE * 0.14, 37)


func _warehouse() -> void:
	_plot(1.45)
	var at: Vector3 = Vector3(0.12, 0, -0.32)
	_house(at, Vector3(1.85, 1.1, 1.6), 0.98, Color("e0a85a"), TIMBER, 5, 5)
	_gable_timber(at + Vector3(0, 1.4, 0.8), 1.85, 0.98)
	# Cửa đôi chéo thanh, mái hiên sọc.
	var door: Vector3 = at + Vector3(0, 0.3, 0.82)
	_m.box(TIMBER_DARK, Vector3(1.02, 0.86, 0.06), door, Vector3.ZERO, 0.02)
	for side: float in [-1.0, 1.0]:
		_m.box(PLANK, Vector3(0.44, 0.76, 0.05), door + Vector3(side * 0.235, 0.03, 0.03), Vector3.ZERO, 0.01)
		for turn: float in [-30.0, 30.0]:
			_m.box(TIMBER, Vector3(0.065, 0.80, 0.03), door + Vector3(side * 0.235, 0.01, 0.07), Vector3(0, 0, turn), 0)
	for stripe: int in 7:
		_m.box(Color("e4705a") if stripe % 2 == 0 else Color("fbf3e0"), Vector3(0.18, 0.05, 0.44), at + Vector3(-0.54 + stripe * 0.18, 1.18, 1.0), Vector3(26, 0, 0), 0)
	_m.log_piece(TIMBER, TIMBER, at + Vector3(0, 1.78, 0.84), at + Vector3(0, 1.78, 0.90), 0.17, 12)
	_m.log_piece(GLASS, GLASS, at + Vector3(0, 1.78, 0.85), at + Vector3(0, 1.78, 0.92), 0.115, 12)
	_window(at + Vector3(-0.95, 0.68, 0.0), 0.5, 0.46, false, -90.0)
	_lantern(at + Vector3(0.75, 0.95, 0.84))
	# Hàng xếp bên trái.
	_crate(Vector3(-1.05, 0, 0.35), 0.42, 8)
	_crate(Vector3(-1.02, 0, 0.85), 0.36, -12)
	_crate(Vector3(-1.04, 0.42, 0.42), 0.32, 24)
	_barrel(Vector3(-0.55, 0, 0.98), 0.19, 0.42)
	for bag: Vector3 in [Vector3(0.88, 0.16, 0.85), Vector3(1.12, 0.14, 0.62)]:
		_m.ellipsoid(Color("dcc391"), bag, Vector3(0.2, 0.2, 0.17), Basis.IDENTITY, 8, 5)
		_m.ellipsoid(Color("c4a26a"), bag + Vector3(0, 0.2, 0), Vector3(0.07, 0.07, 0.07), Basis.IDENTITY, 6, 4)


## Học viện: nhà giảng mái xanh thẫm bên phải, tháp quan sát tròn có vòm và kính thiên văn bên trái.
func _academy() -> void:
	_plot(1.45)
	var slate: Color = Color("5b6fa8")
	var hall: Vector3 = Vector3(0.38, 0, -0.3)
	_house(hall, Vector3(1.5, 0.95, 1.45), 0.85, slate, TIMBER, 4, 4)
	_gable_timber(hall + Vector3(0, 1.25, 0.72), 1.5, 0.85)
	_door(hall + Vector3(0.14, 0.24, 0.74), 0.5, 0.82, TIMBER_DARK, HONEY.darkened(0.15))
	_m.log_piece(HONEY, HONEY, hall + Vector3(0, 1.52, 0.76), hall + Vector3(0, 1.52, 0.83), 0.16, 12)
	_m.log_piece(GLASS, GLASS, hall + Vector3(0, 1.52, 0.78), hall + Vector3(0, 1.52, 0.86), 0.11, 12)
	_lantern(hall + Vector3(0.58, 0.85, 0.76))
	# Tháp quan sát.
	var tower: Vector3 = Vector3(-0.72, 0, -0.38)
	_m.log_piece(STONE, STONE, tower, tower + Vector3(0, 0.3, 0), 0.58, 14)
	_m.least_light = 0.86
	_m.log_piece(PLASTER, PLASTER, tower + Vector3(0, 0.28, 0), tower + Vector3(0, 1.72, 0), 0.5, 14, 0.47)
	_m.least_light = 0.0
	for i: int in 6:
		var angle: float = TAU * (i + 0.5) / 6
		var out: Vector3 = Vector3(cos(angle), 0, sin(angle))
		_m.log_piece(TIMBER, TIMBER, tower + out * 0.5 + Vector3(0, 0.28, 0), tower + out * 0.48 + Vector3(0, 1.72, 0), 0.045, 6)
	_m.log_piece(TIMBER, TIMBER, tower + Vector3(0, 1.68, 0), tower + Vector3(0, 1.82, 0), 0.62, 14, 0.62)
	_m.ellipsoid(slate, tower + Vector3(0, 1.8, 0), Vector3(0.57, 0.54, 0.57), Basis.IDENTITY, 14, 8)
	for i: int in 6:
		var angle: float = TAU * i / 6
		var rib: Vector3 = Vector3(cos(angle), 0, sin(angle))
		_m.tube([tower + rib * 0.56 + Vector3(0, 1.8, 0), tower + rib * 0.48 + Vector3(0, 2.07, 0), tower + rib * 0.27 + Vector3(0, 2.27, 0), tower + Vector3(0, 2.34, 0)], [0.03, 0.03, 0.03, 0.03], HONEY.darkened(0.12), Color.TRANSPARENT, 5)
	# Kính thiên văn thò khỏi vòm, hướng về phía camera.
	var eye: Vector3 = tower + Vector3(-0.16, 2.06, 0.26)
	var aim: Vector3 = Vector3(-0.42, 0.5, 0.62).normalized()
	_m.log_piece(HONEY.darkened(0.2), HONEY.darkened(0.2), eye, eye + aim * 0.42, 0.12, 10)
	_m.log_piece(HONEY, GLASS, eye + aim * 0.36, eye + aim * 0.78, 0.155, 10, 0.175)
	for turn: float in [-60.0, 5.0]:
		var side: Vector3 = Vector3(sin(deg_to_rad(turn)), 0, cos(deg_to_rad(turn)))
		_window(tower + side * 0.47 + Vector3(0, 1.0, 0), 0.32, 0.42, false, turn)
	# Bàn sách ngoài sân: chồng sách, sách mở và quả địa cầu.
	var desk: Vector3 = Vector3(-0.62, 0, 0.82)
	_m.box(TIMBER, Vector3(0.92, 0.07, 0.5), desk + Vector3(0, 0.36, 0), Vector3.ZERO, 0.02)
	for x: float in [-0.38, 0.38]:
		_m.box(TIMBER_DARK, Vector3(0.09, 0.36, 0.4), desk + Vector3(x, 0, 0), Vector3.ZERO, 0)
	for i: int in 4:
		_m.box([Color("c2412d"), TEAL, HONEY, Color("8a6bd1")][i] as Color, Vector3(0.27, 0.075, 0.2), desk + Vector3(-0.28, 0.43 + i * 0.078, 0), Vector3(0, [8, -14, 5, 20][i] as float, 0), 0.012)
	for side: float in [-1.0, 1.0]:
		_m.box(Color("fbf3e0"), Vector3(0.16, 0.03, 0.24), desk + Vector3(0.06 + side * 0.078, 0.45, 0.06), Vector3(0, 0, side * 12), 0)
	_m.log_piece(TIMBER_DARK, TIMBER_DARK, desk + Vector3(0.34, 0.43, -0.04), desk + Vector3(0.34, 0.52, -0.04), 0.05, 7)
	_m.ellipsoid(TEAL_LIGHT, desk + Vector3(0.34, 0.63, -0.04), Vector3.ONE * 0.13, Basis.IDENTITY, 10, 6)
	_bush(Vector3(1.12, 0, 0.92), 0.24, true)


func _crystal_mine() -> void:
	_plot(1.45, DIRT.lerp(ROCK, 0.3))
	var rock: Color = Color("c4b9a3")
	_rocks(rock, [Vector4(-0.32, 0.4, -0.55, 0.85), Vector4(0.52, 0.42, -0.55, 0.85), Vector4(0.08, 0.85, -0.62, 0.68), Vector4(-0.98, 0.18, -0.1, 0.4), Vector4(1.0, 0.2, 0.05, 0.42)])
	_mine_mouth(Vector3(0.05, 0, 0.14), rock, 0.72, 0.8, TEAL)
	for side: float in [-1.0, 1.0]:
		_m.box(TEAL, Vector3(0.72, 0.08, 0.42), Vector3(0.05 + side * 0.29, 1.08, 0.38), Vector3(0, 0, -side * 30), 0.02)
	for shard: Array in [[Vector3(0.1, 1.3, -0.55), Vector3(0, 1, 0), 0.17, 0.85], [Vector3(-0.2, 1.36, -0.4), Vector3(-0.5, 1, 0.2), 0.12, 0.62], [Vector3(0.36, 1.25, -0.5), Vector3(0.5, 1, 0.1), 0.12, 0.58],
			[Vector3(-0.92, 0.78, -0.15), Vector3(-0.6, 1, 0.35), 0.14, 0.7], [Vector3(-1.12, 0.36, 0.12), Vector3(-0.7, 1, 0.5), 0.1, 0.5], [Vector3(0.95, 0.65, -0.2), Vector3(0.4, 1, 0.1), 0.13, 0.55]] as Array[Array]:
		var spot: Vector3 = shard[0]
		var lean: Vector3 = shard[1]
		var radius: float = shard[2]
		var length: float = shard[3]
		_m.gem(Color("93cdee") if spot.x < 0.2 else Color("c3a6ee"), spot, lean, radius, length)
	_lantern(Vector3(0.05, 0.98, 0.56))
	_barrel(Vector3(-0.8, 0, 0.8), 0.23, 0.32)
	for i: int in 4:
		_m.gem([Color("93cdee"), Color("c3a6ee")][i % 2] as Color, Vector3(-0.88 + (i % 2) * 0.16, 0.26, 0.72 + (i / 2) * 0.16), Vector3(-0.2 + (i % 2) * 0.4, 1, 0.1), 0.06, 0.24)


func _crystal_vault() -> void:
	_plot(0.98)
	var wall: Color = Color("e4ddcb")
	_m.log_piece(STONE, STONE, Vector3.ZERO, Vector3(0, 0.18, 0), 0.8, 12)
	_m.log_piece(wall, wall, Vector3(0, 0.16, 0), Vector3(0, 1.16, 0), 0.68, 12, 0.66)
	for i: int in 6:
		var angle: float = TAU * (i + 0.5) / 6
		_m.log_piece(TEAL, TEAL, Vector3(cos(angle) * 0.7, 0.14, sin(angle) * 0.7), Vector3(cos(angle) * 0.68, 1.2, sin(angle) * 0.68), 0.06, 6)
	# Mái vòm lợp ngói xanh.
	var tile: Color = Color("7298c9")
	var profile: Array[Vector2] = [Vector2(0.84, 1.12), Vector2(0.76, 1.38), Vector2(0.60, 1.61), Vector2(0.39, 1.79), Vector2(0.14, 1.88)]
	_m.log_piece(TEAL, TEAL, Vector3(0, 1.08, 0), Vector3(0, 1.17, 0), 0.80, 14, 0.83)
	for row: int in 4:
		var count: int = [18, 16, 12, 8][row]
		for i: int in count:
			var angle: float = TAU * (i + 0.5 * (row % 2)) / count
			var out: Vector3 = Vector3(cos(angle), 0, sin(angle))
			var low: Vector3 = out * profile[row].x + Vector3(0, profile[row].y, 0)
			var high: Vector3 = out * profile[row + 1].x + Vector3(0, profile[row + 1].y, 0)
			_tile(high, (low - high) * 1.18, Vector3(-out.z, 0, out.x), TAU * profile[row].x / count, tile)
	_m.log_piece(TEAL, TEAL_LIGHT, Vector3(0, 1.82, 0), Vector3(0, 1.96, 0), 0.22, 10)
	for i: int in 5:
		var angle: float = TAU * i / 5 + 0.4
		_m.gem(Color("a9c4f2") if i % 2 == 0 else Color("cdb2f0"), Vector3(0, 1.9, 0), Vector3(cos(angle) * 0.5, 1, sin(angle) * 0.5), 0.07, 0.34)
	_m.gem(Color("b9e0f5"), Vector3(0, 1.92, 0), Vector3.UP, 0.1, 0.52)
	_door(Vector3(0, 0.12, 0.68), 0.46, 0.82, TEAL.darkened(0.15), TEAL_LIGHT)
	for turn: float in [-90.0, -45.0, 45.0]:
		var out: Vector3 = Vector3(sin(deg_to_rad(turn)), 0, cos(deg_to_rad(turn)))
		_m.log_piece(TEAL, TEAL, out * 0.66 + Vector3(0, 0.62, 0), out * 0.72 + Vector3(0, 0.62, 0), 0.16, 10)
		_m.log_piece(Color("c9b6ee"), Color("c9b6ee"), out * 0.67 + Vector3(0, 0.62, 0), out * 0.74 + Vector3(0, 0.62, 0), 0.11, 10)


# ── Bộ phận dùng chung ──────────────────────────────────────────────────────

## Nền đất quanh nhà, mép hòa vào màu cỏ.
func _plot(half: float, dirt: Color = DIRT) -> void:
	const SIDES: int = 28
	_m.least_light = 0.72
	var center: int = _m.add_vertex(Vector3(0, 0.05, 0), Vector3.UP, dirt)
	var rings: Array[PackedInt32Array] = [[], []]
	for ring: int in 2:
		for i: int in SIDES:
			var angle: float = TAU * i / SIDES
			var reach: float = half * [0.86, 1.02][ring] * pow(pow(absf(cos(angle)), 5.0) + pow(absf(sin(angle)), 5.0), -0.2) * (1.0 + 0.035 * sin(angle * 7.0) + 0.02 * cos(angle * 11.0))
			rings[ring].append(_m.add_vertex(Vector3(cos(angle) * reach, 0.05 if ring == 0 else 0.012, sin(angle) * reach), Vector3.UP, dirt if ring == 0 else GRASS))
	for i: int in SIDES:
		var next: int = (i + 1) % SIDES
		_m.add_face(center, rings[0][i], rings[0][next])
		_m.add_face(rings[0][i], rings[0][next], rings[1][next])
		_m.add_face(rings[0][i], rings[1][next], rings[1][i])
	_m.least_light = 0.0


func _path(from_z: float, to_z: float, x: float) -> void:
	for i: int in 3:
		_m.log_piece(STONE.lightened(0.1), STONE.lightened(0.16 + 0.04 * (i % 2)), Vector3(x + 0.13 * sin(i * 2.4), 0, lerpf(from_z, to_z, (i + 0.5) / 3)),
			Vector3(x + 0.13 * sin(i * 2.4), 0.085, lerpf(from_z, to_z, (i + 0.5) / 3)), 0.2, 7)


func _house(at: Vector3, size: Vector3, roof_height: float, tile: Color, trim: Color, rows: int, columns: int) -> void:
	# Móng đá xếp.
	_m.box(STONE, Vector3(size.x + 0.16, 0.32, size.z + 0.16), at, Vector3.ZERO, 0.04)
	for i: int in int(size.x / 0.55):
		_m.box(STONE.lightened(_random.randf_range(-0.02, 0.14)), Vector3(0.45, 0.2 + 0.06 * (i % 2), 0.1), at + Vector3(-size.x / 2 + 0.3 + i * 0.55, 0.03, size.z / 2 + 0.08), Vector3.ZERO, 0)
	for i: int in int(size.z / 0.55):
		_m.box(STONE.lightened(_random.randf_range(-0.02, 0.14)), Vector3(0.1, 0.2 + 0.06 * (i % 2), 0.45), at + Vector3(-size.x / 2 - 0.08, 0.03, -size.z / 2 + 0.3 + i * 0.55), Vector3.ZERO, 0)
	_m.least_light = 0.86
	_m.box(PLASTER, size, at + Vector3(0, 0.3, 0), Vector3.ZERO, 0)
	var top: float = 0.3 + size.y
	for z: float in [-size.z / 2, size.z / 2]:
		_m.slab(PLASTER, PackedVector2Array([Vector2(-size.x / 2, 0), Vector2(size.x / 2, 0), Vector2(0, roof_height)]), 0.06, at + Vector3(0, top, z * 0.98))
	_m.least_light = 0.0
	var post: float = 0.055 * size.x + 0.05
	for x: float in [-1.0, 1.0]:
		for z: float in [-1.0, 1.0]:
			_m.box(TIMBER, Vector3(post, size.y - post * 0.7, post), at + Vector3(x * size.x / 2, 0.3, z * size.z / 2), Vector3.ZERO, 0.025 if z > 0 else 0.0)
	_m.box(TIMBER, Vector3(size.x - post * 0.2, post * 0.85, post * 0.85), at + Vector3(0, top - post * 0.65, size.z / 2 + 0.01), Vector3.ZERO, 0.02)
	_m.box(TIMBER, Vector3(post * 0.6, post * 0.85, size.z), at + Vector3(-size.x / 2, top - post * 1.35, 0), Vector3.ZERO, 0)
	_m.box(TIMBER, Vector3(post * 0.7, size.y - post, post * 0.7), at + Vector3(-size.x / 2 - 0.01, 0.3, 0), Vector3.ZERO, 0)
	_roof(at + Vector3(0, top, 0), size.x, size.z, roof_height, tile, trim, rows, columns)


## Mái hai dốc, nóc chạy theo Z; ngói vảy xếp so le.
func _roof(at: Vector3, width: float, depth: float, height: float, tile: Color, trim: Color, rows: int, columns: int) -> void:
	var over: float = 0.09 * width + 0.10
	var slope: float = height / (width / 2)
	var run: float = width / 2 + over
	var long: float = depth + over * 2.0
	var ridge: Vector3 = at + Vector3(0, height + 0.05, 0)
	for side: float in [-1.0, 1.0]:
		var down: Vector3 = Vector3(side * run, -run * slope, 0)
		var out: Vector3 = Vector3(side * slope, 1, 0).normalized()
		var angle: float = -side * rad_to_deg(atan(slope))
		_m.box(trim.darkened(0.1), Vector3(down.length(), 0.08, long - 0.06), ridge + down / 2 - out * 0.08, Vector3(0, 0, angle), 0)
		for z: float in [-1.0, 1.0]:
			_m.box(trim, Vector3(down.length() + 0.08, 0.17, 0.11), ridge + down * 0.5 - out * 0.10 + Vector3(0, 0, z * long / 2), Vector3(0, 0, angle), 0.025 if z > 0 else 0.0)
		for row: int in rows:
			var shift: float = 0.5 if row % 2 == 1 else 0.0
			for column: int in columns + (1 if row % 2 == 1 else 0):
				var from: float = clampf((column - shift) / columns, 0, 1)
				var to: float = clampf((column + 1 - shift) / columns, 0, 1)
				var middle: float = ((from + to) / 2 - 0.5) * (long - 0.04)
				_tile(ridge + down * (float(row) / rows) + out * 0.02 + Vector3(0, 0, middle), down * 1.22 / rows, Vector3.BACK, (to - from) * long, tile)
	_m.box(trim, Vector3(0.2, 0.15, long + 0.08), ridge - Vector3(0, 0.03, 0), Vector3.ZERO, 0.05)


## Một viên ngói vảy: mép dưới cong và nhô lên khỏi hàng dưới.
func _tile(top: Vector3, down: Vector3, along: Vector3, width: float, tile: Color) -> void:
	var out: Vector3 = down.cross(along).normalized()
	if out.y < 0:
		out = -out
	var shade: Color = tile.lightened(_random.randf_range(0.0, 0.14)).darkened(_random.randf_range(0.0, 0.10))
	var lift: Vector3 = out * 0.055
	var half: Vector3 = along.normalized() * width * 0.485
	var rim: Array[Vector3] = [top - half, top - half + down * 0.74 + lift * 0.74, top - half * 0.58 + down * 0.95 + lift, top + half * 0.58 + down * 0.95 + lift, top + half + down * 0.74 + lift * 0.74, top + half]
	var ids: PackedInt32Array = []
	for i: int in rim.size():
		ids.append(_m.add_vertex(rim[i], out + (rim[i] - top - down * 0.5).normalized() * 0.25, shade.darkened(0.10) if i == 0 or i == 5 else shade.lightened(0.05)))
	for i: int in range(1, 5):
		_m.add_face(ids[0], ids[i], ids[i + 1])
	for i: int in range(1, 4):
		var face: Vector3 = (rim[i + 1] - rim[i]).cross(out).normalized()
		if face.dot(down) < 0:
			face = -face
		var a: int = _m.add_vertex(rim[i], face, shade.darkened(0.22))
		var b: int = _m.add_vertex(rim[i + 1], face, shade.darkened(0.22))
		_m.add_face(a, b, _m.add_vertex(rim[i + 1] - out * 0.06, face, shade.darkened(0.3)))
		_m.add_face(a, _m.add_vertex(rim[i + 1] - out * 0.06, face, shade.darkened(0.3)), _m.add_vertex(rim[i] - out * 0.06, face, shade.darkened(0.3)))


func _gable_timber(base: Vector3, width: float, height: float) -> void:
	var front: Vector3 = base + Vector3(0, 0, 0.05)
	_m.box(TIMBER, Vector3(0.05 * width, height * 0.34, 0.07), front + Vector3(0, height * 0.60, 0), Vector3.ZERO, 0.015)
	for side: float in [-1.0, 1.0]:
		_m.box(TIMBER, Vector3(0.045 * width, height * 0.5, 0.07), front + Vector3(side * width * 0.25, 0.0, 0), Vector3(0, 0, side * 28), 0)


func _door(base: Vector3, width: float, height: float, wood: Color, frame: Color = TIMBER) -> void:
	for layer: int in 2:
		var grow: float = 0.09 if layer == 0 else 0.0
		var outline: PackedVector2Array = [Vector2(-width / 2 - grow, 0), Vector2(width / 2 + grow, 0)]
		for i: int in 9:
			var angle: float = PI * i / 8
			outline.append(Vector2(cos(angle) * (width / 2 + grow), height - width / 2 + sin(angle) * (width / 2 + grow)))
		_m.slab(frame if layer == 0 else wood, outline, 0.12 if layer == 0 else 0.17, base)
	for i: int in 2:
		_m.box(wood.darkened(0.28), Vector3(0.02, height * 0.84, 0.02), base + Vector3((i - 0.5) * width * 0.34, 0.03, 0.085), Vector3.ZERO, 0)
	for y: float in [0.22, 0.62]:
		_m.box(IRON, Vector3(width * 0.55, 0.05, 0.03), base + Vector3(-width * 0.2, height * y, 0.09), Vector3.ZERO, 0)
	_m.ellipsoid(HONEY, base + Vector3(width * 0.32, height * 0.44, 0.11), Vector3.ONE * 0.045, Basis.IDENTITY, 6, 4)


## Cửa sổ kính có song, bồn hoa. [param base] là giữa mép dưới, [param turn] xoay sang tường bên.
func _window(base: Vector3, width: float, height: float, flowers: bool, turn: float = 0.0) -> void:
	var before: Transform3D = _m.at
	_m.at = Transform3D(Basis(Vector3.UP, deg_to_rad(turn)), base)
	_m.box(TIMBER, Vector3(width, height, 0.1), Vector3.ZERO, Vector3.ZERO, 0)
	_m.box(GLASS, Vector3(width - 0.16, height - 0.16, 0.05), Vector3(0, 0.08, 0.04), Vector3.ZERO, 0)
	_m.box(GLASS.lightened(0.45), Vector3(width * 0.2, height * 0.3, 0.01), Vector3(-width * 0.16, height * 0.52, 0.066), Vector3.ZERO, 0)
	_m.box(TIMBER, Vector3(0.05, height - 0.1, 0.03), Vector3(0, 0.05, 0.07), Vector3.ZERO, 0)
	_m.box(TIMBER, Vector3(width - 0.1, 0.05, 0.03), Vector3(0, height * 0.48, 0.07), Vector3.ZERO, 0)
	if flowers:
		_m.box(TIMBER_DARK, Vector3(width + 0.1, 0.17, 0.2), Vector3(0, -0.12, 0.13), Vector3.ZERO, 0)
		_m.box(LEAF, Vector3(width * 0.95, 0.1, 0.15), Vector3(0, 0.03, 0.14), Vector3.ZERO, 0)
		for i: int in 4:
			var spot: Vector3 = Vector3(-width * 0.38 + i * width * 0.253, 0.10, 0.14)
			_m.ellipsoid([Color("ee6f5c"), Color("f7c948"), Color("fff4e2")][i % 3] as Color, spot + Vector3(0, 0.075, 0.02), Vector3(0.075, 0.06, 0.075), Basis.IDENTITY, 5, 3)
	_m.at = before


func _chimney(base: Vector3, width: float, height: float) -> void:
	_m.box(STONE, Vector3(width, height, width), base, Vector3.ZERO, 0.03)
	for i: int in int(height / 0.32):
		var side: float = -1.0 if i % 2 == 0 else 1.0
		_m.box(STONE.lightened(0.12), Vector3(width * 0.42, 0.13, 0.05), base + Vector3(side * width * 0.2, 0.06 + i * 0.32, width / 2 + 0.01), Vector3.ZERO, 0)
		_m.box(STONE.lightened(0.09), Vector3(0.05, 0.13, width * 0.42), base + Vector3(-width / 2 - 0.01, 0.06 + i * 0.32, side * width * 0.2), Vector3.ZERO, 0)
	_m.box(STONE.darkened(0.08), Vector3(width * 1.25, 0.14, width * 1.25), base + Vector3(0, height, 0), Vector3.ZERO, 0)
	_m.box(IRON.darkened(0.4), Vector3(width * 0.62, 0.03, width * 0.62), base + Vector3(0, height + 0.13, 0), Vector3.ZERO, 0)


func _lantern(spot: Vector3) -> void:
	_m.box(IRON, Vector3(0.05, 0.05, 0.18), spot + Vector3(0, 0.2, 0.03), Vector3.ZERO, 0)
	_m.box(GLOW, Vector3(0.12, 0.16, 0.12), spot + Vector3(0, 0, 0.12), Vector3.ZERO, 0)
	_m.box(IRON, Vector3(0.17, 0.05, 0.17), spot + Vector3(0, 0.155, 0.12), Vector3.ZERO, 0, Vector2(0.5, 0.5))
	_m.box(IRON, Vector3(0.15, 0.03, 0.15), spot + Vector3(0, -0.03, 0.12), Vector3.ZERO, 0)


func _bush(spot: Vector3, size: float, flowers: bool) -> void:
	for i: int in 3:
		var angle: float = TAU * i / 3 + spot.x
		_m.ellipsoid(LEAF.lightened(0.07 * i), spot + Vector3(cos(angle) * size * 0.55, size * 0.6, sin(angle) * size * 0.55), Vector3(size, size * 0.85, size) * 0.8, Basis.IDENTITY, 7, 4, 0.05, i)
	if flowers:
		for i: int in 5:
			var angle: float = TAU * i / 5 + 0.5
			_m.ellipsoid(Color("f7a1b4") if i % 2 == 0 else Color("fff4e2"), spot + Vector3(cos(angle) * size * 0.75, size * 1.12, sin(angle) * size * 0.75), Vector3.ONE * 0.065, Basis.IDENTITY, 5, 3)


func _barrel(base: Vector3, radius: float, height: float) -> void:
	_m.log_piece(PLANK, PLANK.darkened(0.25), base, base + Vector3(0, height / 2, 0), radius * 0.84, 10, radius)
	_m.log_piece(PLANK, PLANK.darkened(0.3), base + Vector3(0, height / 2, 0), base + Vector3(0, height, 0), radius, 10, radius * 0.84)
	for y: float in [0.22, 0.72]:
		_m.log_piece(IRON, IRON, base + Vector3(0, height * y, 0), base + Vector3(0, height * (y + 0.09), 0), radius * 0.985, 10)


func _crate(base: Vector3, size: float, turn: float) -> void:
	_m.box(PLANK, Vector3.ONE * size * 0.92, base + Vector3(0, size * 0.04, 0), Vector3(0, turn, 0), 0)
	var spin: Basis = Basis(Vector3.UP, deg_to_rad(turn))
	for x: float in [-1.0, 1.0]:
		for z: float in [-1.0, 1.0]:
			_m.box(TIMBER, Vector3(size * 0.16, size, size * 0.16), base + spin * Vector3(x, 0, z) * size * 0.44, Vector3(0, turn, 0), 0)
	for y: float in [0.0, 0.84]:
		_m.box(TIMBER, Vector3(size, size * 0.16, size * 0.16), base + spin * Vector3(0, y, 0.44) * size, Vector3(0, turn, 0), 0)
		_m.box(TIMBER, Vector3(size * 0.16, size * 0.16, size), base + spin * Vector3(-0.44, y, 0) * size, Vector3(0, turn, 0), 0)


func _log(from: Vector3, to: Vector3, radius: float) -> void:
	_m.log_piece(TIMBER.darkened(_random.randf() * 0.12), Color("ecc88d"), from, to, radius, 9)


func _fence(from: Vector3, to: Vector3, posts: int) -> void:
	for i: int in posts:
		_m.box(TIMBER, Vector3(0.1, 0.42, 0.1), from.lerp(to, float(i) / (posts - 1)), Vector3.ZERO, 0.02)
	var turn: float = rad_to_deg(atan2(to.x - from.x, to.z - from.z))
	for y: float in [0.13, 0.28]:
		_m.box(PLANK, Vector3(0.04, 0.07, from.distance_to(to)), (from + to) / 2 + Vector3(0, y, 0), Vector3(0, turn, 0), 0)


## Vector4 là (x, y, z, bán kính).
func _rocks(color: Color, lumps: Array[Vector4]) -> void:
	for i: int in lumps.size():
		var lump: Vector4 = lumps[i]
		_m.rock(color.darkened(0.04 * (i % 3)), Vector3(lump.x, lump.y, lump.z), Vector3(lump.w, lump.w * 0.95, lump.w * 0.86), i * 13 + int(color.r * 100), i * 0.9)
	for i: int in 5:
		var angle: float = 0.5 + i * 1.25
		_m.rock(color.lightened(0.06), Vector3(cos(angle) * 1.15, 0.06, sin(angle) * 1.12), Vector3.ONE * _random.randf_range(0.11, 0.18), i * 5 + 60)
	for lump: Vector4 in lumps.slice(0, 3):
		_m.ellipsoid(MOSS, Vector3(lump.x, lump.y + lump.w * 0.80, lump.z), Vector3(lump.w * 0.55, lump.w * 0.17, lump.w * 0.5), Basis.IDENTITY, 9, 4, 0.08, int(lump.w * 100))


func _mine_mouth(base: Vector3, rock: Color, width: float, height: float, wood: Color) -> void:
	_m.rock(rock.darkened(0.05), base + Vector3(0, height * 0.55, -0.28), Vector3(width * 0.95, height * 0.75, 0.55), 91)
	_m.box(Color("3b2c26"), Vector3(width, height, 0.3), base + Vector3(0, 0.02, 0.12), Vector3.ZERO, 0)
	for side: float in [-1.0, 1.0]:
		_m.box(wood, Vector3(0.16, height + 0.05, 0.18), base + Vector3(side * width * 0.5, 0, 0.3), Vector3(0, 0, side * 4), 0.03)
	for i: int in 3:
		_m.log_piece(wood.lightened(0.05 * i), wood.lightened(0.3), base + Vector3(-width * 0.72, height + 0.09 + 0.05 * (2 - i), 0.36 - i * 0.19), base + Vector3(width * 0.72, height + 0.09 + 0.05 * (2 - i), 0.36 - i * 0.19), 0.105, 8)


func _cart(base: Vector3, load_color: Color, shiny: bool) -> void:
	for side: float in [-1.0, 1.0]:
		_m.box(IRON.lightened(0.1), Vector3(0.05, 0.05, 1.0), base + Vector3(side * 0.17, 0.03, -0.12), Vector3.ZERO, 0)
		for z: float in [-0.13, 0.13]:
			_m.log_piece(IRON, IRON.lightened(0.2), base + Vector3(side * 0.16, 0.14, z), base + Vector3(side * 0.23, 0.14, z), 0.09, 9)
	for i: int in 4:
		_m.box(TIMBER_DARK, Vector3(0.5, 0.04, 0.09), base + Vector3(0, 0.01, -0.52 + i * 0.27), Vector3.ZERO, 0)
	_m.at = Transform3D(Basis.from_scale(Vector3(1, -1, 1)), base + Vector3(0, 0.46, 0))
	_m.box(PLANK, Vector3(0.52, 0.29, 0.58), Vector3.ZERO, Vector3.ZERO, 0.02, Vector2(0.74, 0.8))
	_m.at = Transform3D.IDENTITY
	_m.box(IRON, Vector3(0.56, 0.06, 0.62), base + Vector3(0, 0.42, 0), Vector3.ZERO, 0.015)
	for i: int in 5:
		var angle: float = TAU * i / 5
		_m.rock(load_color, base + Vector3(cos(angle) * 0.13, 0.5 + (0.03 if shiny else 0.02) * (i % 2), sin(angle) * 0.15), Vector3.ONE * 0.12, 80 + i)


func _ferns(spot: Vector3, length: float) -> void:
	for i: int in 7:
		var angle: float = TAU * i / 7
		var out: Vector3 = Vector3(cos(angle), 0.75, sin(angle))
		_m.blade(LEAF.darkened(0.1), LEAF.lightened(0.2), spot, out, Vector3(-cos(angle), 1.2, -sin(angle)), length, length * 0.17,
			[Vector2(0, 0.3), Vector2(0.4, 1.0), Vector2(0.75, 0.6), Vector2(1, 0)], 0.1, -0.35)
