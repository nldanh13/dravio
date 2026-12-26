class_name BattleShore
extends Node3D
## Bãi biển làm nền cho trận đấu: một mặt đất vẽ bằng shader, một lưới gộp vật dựng bằng code và vật cảnh riêng của vùng.
## Năm vùng cùng là bờ biển nhưng khác màu cát và khác vật hai bên.

const LEAF: Color = Color("5fa844")
const TRUNK: Color = Color("b98352")
const STONE: Color = Color("a7a49a")
const BASALT: Color = Color("6f6263")
const MARBLE: Color = Color("cfc8b0")
const LAVA: Color = Color("ff8a35")
const CORALS: Array[Color] = [Color("f08a72"), Color("c78fdb"), Color("f3a95c"), Color("ee86a4")]
const CRYSTALS: Array[Color] = [Color("8fe3e4"), Color("c4a0f0"), Color("a9c8ff")]
## Màu cát và cỏ của từng vùng.
const SAND: Dictionary[String, Color] = {
	"forest": Color("efd6a2"), "shore": Color("f1d8a8"), "cave": Color("cbb09a"), "ridge": Color("e6d8b4"), "ruins": Color("e2d3b4"),
}
const GRASS: Dictionary[String, Color] = {
	"forest": Color("8fc45a"), "shore": Color("9ccb68"), "cave": Color("8d7d78"), "ridge": Color("93bd74"), "ruins": Color("93c79a"),
}
## "scene" là vật cảnh của họa sĩ, props/Arena_<vùng>.res.
## Vật dựng ở hai bên: tên, chỗ đứng (x là khoảng cách từ giữa sân, đối xứng thì lệch nhẹ) và cỡ.
const SIDES: Dictionary[String, Array] = {
	"forest": [["palm", 5.5, -4.6, 1.0], ["palm", 9.1, -2.2, 1.15], ["scene", 6.8, -3.3, 1.0], ["fence", 5.3, -4.9, 1.0], ["palm", 10.1, 1.2, 1.1], ["bush", 8.7, 0.4, 0.9], ["scene", 8.3, 2.7, 0.65], ["bush", 10.1, 3.6, 1.1]],
	"shore": [["palm", 5.5, -4.9, 1.05], ["scene", 6.8, -3.4, 1.0], ["palm", 9.9, -0.6, 1.1], ["bush", 8.7, -1.8, 0.9], ["coral", 8.1, 1.6, 1.0], ["scene", 9.0, 2.6, 0.7], ["coral", 7.3, 3.6, 0.8]],
	"cave": [["scene", 6.7, -4.0, 1.0], ["lava", 8.9, -3.2, 1.0], ["basalt", 8.7, -0.8, 1.2], ["palm", 5.7, -5.0, 0.8], ["basalt", 9.9, 1.6, 1.5], ["scene", 8.1, 3.0, 0.6]],
	"ridge": [["scene", 6.7, -4.2, 1.1], ["palm", 8.9, -3.2, 1.05], ["rock", 9.3, -0.4, 1.3], ["bush", 8.1, 0.6, 0.9], ["palm", 10.3, 1.8, 1.0], ["scene", 8.4, 3.0, 0.6]],
	"ruins": [["scene", 6.4, -4.2, 1.05], ["crystal", 7.9, -3.4, 0.9], ["palm", 9.3, -3.0, 1.0], ["column", 9.1, -0.2, 1.0], ["crystal", 8.1, 1.4, 0.8], ["bush", 9.7, 1.8, 1.0], ["scene", 8.2, 3.2, 0.6]],
}

## Số ô mỗi bên tính từ ô giữa sân.
const REACH: Vector2i = Vector2i(4, 2)

static var _grain: ImageTexture

var _random: RandomNumberGenerator = RandomNumberGenerator.new()
var _toys: ToyMesh = ToyMesh.new()
var _scenes: Array[Transform3D] = []


## [param stands] là chỗ đứng của từng đơn vị: ô đó được viền màu đội và không lát đá.
func _init(place: String, stands: PackedVector2Array = []) -> void:
	_random.seed = place.hash()
	var ground: PlaneMesh = PlaneMesh.new()
	ground.size = Vector2(90, 60)
	var look: ShaderMaterial = ShaderMaterial.new()
	look.shader = preload("res://shaders/battle_shore.gdshader")
	look.set_shader_parameter("sand", SAND[place])
	look.set_shader_parameter("grass", GRASS[place])
	look.set_shader_parameter("grain", _noise())
	look.set_shader_parameter("cell", BattleReplay.CELL)
	look.set_shader_parameter("reach", Vector2(REACH))
	look.set_shader_parameter("motion", 0.0 if Settings.reduced_motion else 1.0)
	ground.material = look
	var floor_node: MeshInstance3D = MeshInstance3D.new()
	floor_node.mesh = ground
	floor_node.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	add_child(floor_node)
	for at: Vector2 in stands:
		_stand(at, SAND[place])
	_paving(stands, BASALT.lightened(0.12) if place == "cave" else STONE.lightened(0.08), GRASS[place])
	for side: float in [-1.0, 1.0]:
		for piece: Array in SIDES[place]:
			_place(piece[0] as String, Vector3(side * ((piece[1] as float) + _random.randf_range(-0.35, 0.35)), 0, (piece[2] as float) + _random.randf_range(-0.35, 0.35)), piece[3] as float)
	for i: int in 16:
		# Vỏ sò và sao biển quanh rìa sân, không nằm dưới chân hai đội.
		var at: Vector3 = Vector3(_random.randf_range(-8.2, 8.2), 0.03, _random.randf_range(3.8, 5.6) if i % 2 == 0 else _random.randf_range(-4.8, -3.8))
		if i % 3 == 0:
			_starfish(at)
		elif i % 3 == 1:
			_shell(at)
		else:
			_toys.ball(at, Vector3(0.22, 0.12, 0.17), STONE.lightened(0.15), 6)
	add_child(_toys.build())
	_dress("%sArena_%s.res" % [BuildingView.PROPS, place])


## Mọi bản của vật cảnh vẽ trong một lượt.
func _dress(path: String) -> void:
	var batch: MultiMeshInstance3D = MultiMeshInstance3D.new()
	batch.multimesh = MultiMesh.new()
	batch.multimesh.transform_format = MultiMesh.TRANSFORM_3D
	batch.multimesh.mesh = load(path)
	batch.multimesh.instance_count = _scenes.size()
	for i: int in _scenes.size():
		batch.multimesh.set_instance_transform(i, _scenes[i])
	add_child(batch)


static func _noise() -> ImageTexture:
	if _grain == null:
		var noise: FastNoiseLite = FastNoiseLite.new()
		noise.frequency = 0.035
		noise.fractal_octaves = 3
		var picture: Image = noise.get_seamless_image(128, 128)
		picture.generate_mipmaps()
		_grain = ImageTexture.create_from_image(picture)
	return _grain


func _place(kind: String, at: Vector3, size: float) -> void:
	match kind:
		"scene":
			# Quay nhẹ vào giữa sân, hai bên không giống hệt nhau.
			_scenes.append(Transform3D(Basis(Vector3.UP, deg_to_rad(-signf(at.x) * _random.randf_range(12, 38))).scaled(Vector3.ONE * size), at))
		"palm":
			_palm(at, size)
		"bush":
			_bush(at, size)
		"rock":
			_rocks(at, size, STONE, GRASS["forest"])
		"basalt":
			_rocks(at, size, BASALT, BASALT.lightened(0.14))
		"lava":
			_volcano(at, size)
		"coral":
			_coral(at, size)
		"crystal":
			_crystal(at, size)
		"column":
			_column(at, size)
		"fence":
			_fence(at, size)


## Ô có người đứng: viền xanh cho đội mình ở bên trái, viền đỏ cho địch.
func _stand(at: Vector2, sand: Color) -> void:
	var half: Vector2 = BattleReplay.CELL / 2 - Vector2.ONE * 0.07
	var tint: Color = Palette.MOSS if at.x < 0.0 else Palette.DANGER
	for layer: Array in [[0.0, tint.lerp(sand, 0.35)], [0.07, sand.lerp(tint, 0.16)]]:
		var room: Vector2 = half - Vector2.ONE * (layer[0] as float)
		const CUT: float = 0.16
		var edge: PackedVector2Array = []
		for corner: int in 4:
			var out: Vector2 = Vector2(1 if corner in [0, 3] else -1, 1 if corner < 2 else -1)
			for step: int in 4:
				edge.append(out * (room - Vector2.ONE * CUT) + Vector2.from_angle((corner + step / 3.0) * PI / 2) * CUT)
		_toys.patch(Vector3(at.x, 0.01 + (layer[0] as float) * 0.1, at.y), edge, layer[1] as Color)


## Vài ô sân lát đá vụn phủ rêu, bốn phiến vừa khít trong vạch của ô.
func _paving(stands: PackedVector2Array, stone: Color, moss: Color) -> void:
	var room: Vector2 = BattleReplay.CELL - Vector2.ONE * 0.26
	for column: int in range(-REACH.x, REACH.x + 1):
		for row: int in range(-REACH.y, REACH.y + 1):
			if _random.randf() > 0.2 or stands.has(Vector2(column, row) * BattleReplay.CELL):
				continue
			var from: Vector2 = Vector2(column, row) * BattleReplay.CELL - room / 2
			var cut: Vector2 = room * Vector2(_random.randf_range(0.42, 0.6), _random.randf_range(0.42, 0.58))
			var jog: float = 0.08
			for part: Rect2 in [Rect2(0, 0, cut.x, cut.y), Rect2(cut.x, 0, room.x - cut.x, cut.y + jog), Rect2(0, cut.y, cut.x + jog, room.y - cut.y), Rect2(cut.x + jog, cut.y + jog, room.x - cut.x - jog, room.y - cut.y - jog)] as Array[Rect2]:
				var middle: Vector2 = from + part.get_center()
				var tint: Color = moss if _random.randf() < 0.22 else stone
				_toys.patch(Vector3(middle.x, 0.012, middle.y), _slab(part.size / 2 - Vector2.ONE * 0.012), tint.darkened(0.24))
				_toys.patch(Vector3(middle.x, 0.022, middle.y - 0.015), _slab(part.size / 2 - Vector2.ONE * 0.04), tint.lightened(_random.randf_range(0.0, 0.12)))


## Phiến đá chữ nhật vát góc.
func _slab(half: Vector2) -> PackedVector2Array:
	var cut: float = minf(half.x, half.y) * _random.randf_range(0.35, 0.6)
	return [Vector2(-half.x, cut - half.y), Vector2(cut - half.x, -half.y), Vector2(half.x - cut, -half.y), Vector2(half.x, cut - half.y),
		Vector2(half.x, half.y - cut), Vector2(half.x - cut, half.y), Vector2(cut - half.x, half.y), Vector2(-half.x, half.y - cut)]


func _palm(at: Vector3, size: float) -> void:
	var lean: Vector3 = Vector3(-signf(at.x) * _random.randf_range(0.5, 0.9), 0, _random.randf_range(-0.2, 0.3)) * size
	var foot: Vector3 = at
	const RINGS: int = 7
	for i: int in RINGS:
		var rise: float = (i + 1.0) / RINGS
		var top: Vector3 = at + lean * rise * rise + Vector3.UP * 2.7 * size * rise
		_toys.limb(foot, top, lerpf(0.24, 0.15, rise) * size, lerpf(0.20, 0.13, rise) * size, TRUNK if i % 2 == 0 else TRUNK.darkened(0.12))
		foot = top
	for i: int in 3:
		_toys.ball(foot + Vector3(cos(i * 2.1) * 0.2, -0.12, sin(i * 2.1) * 0.2) * size, Vector3.ONE * 0.28 * size, Color("8a5a35"), 8)
	var turn: float = _random.randf() * TAU
	for i: int in 9:
		_frond(foot, turn + TAU * i / 9 + _random.randf_range(-0.12, 0.12), _random.randf_range(1.45, 1.8) * size, LEAF.lightened(0.14) if i % 2 == 0 else LEAF.darkened(0.06))
	_tuft(at, size)


## Tàu lá cong xuống, gấp đôi theo gân giữa, mép răng cưa.
func _frond(from: Vector3, angle: float, reach: float, color: Color) -> void:
	var way: Vector3 = Vector3(cos(angle), 0, sin(angle))
	var across: Vector3 = Vector3(-way.z, 0, way.x)
	const STEPS: int = 7
	var spine: PackedVector3Array = []
	for i: int in STEPS + 1:
		var t: float = float(i) / STEPS
		spine.append(from + way * reach * t + Vector3.UP * reach * (0.55 * t - 1.05 * t * t))
	for i: int in STEPS:
		var t: float = (i + 0.6) / STEPS
		var wide: float = reach * 0.24 * sin(PI * pow(t, 0.6)) + 0.03
		for side: float in [-1.0, 1.0]:
			var tip: Vector3 = spine[i].lerp(spine[i + 1], 0.9) + across * side * wide - Vector3.UP * wide * 0.45 + way * wide * 0.35
			var normal: Vector3 = (Vector3.UP + across * side * 0.45 + way * t * 0.5).normalized()
			var shade: Color = color if side > 0 else color.darkened(0.1)
			_toys.triangle([spine[i], spine[i + 1], tip], [normal, normal, normal], shade)
			_toys.triangle([spine[i], tip, spine[i] + across * side * wide * 0.55 - Vector3.UP * wide * 0.2], [normal, normal, normal], shade)


func _tuft(at: Vector3, size: float) -> void:
	for i: int in 7:
		var way: Vector3 = Vector3(cos(i * 0.9), 0, sin(i * 0.9)) * 0.3 * size
		var up: Vector3 = way * 1.5 + Vector3.UP * _random.randf_range(0.3, 0.5) * size
		var side: Vector3 = Vector3(-way.z, 0, way.x) * 0.35
		_toys.triangle([at + way * 0.5 - side, at + way * 0.5 + side, at + up], [Vector3.UP, Vector3.UP, Vector3.UP], LEAF.lightened(0.05 * (i % 3)))


func _bush(at: Vector3, size: float) -> void:
	var blobs: Array[Vector4] = [Vector4(0, 0.42, 0, 1.15), Vector4(-0.5, 0.3, 0.15, 0.8), Vector4(0.52, 0.32, 0.1, 0.85), Vector4(0.1, 0.28, 0.45, 0.75)]
	for i: int in blobs.size():
		var blob: Vector4 = blobs[i]
		_toys.ball(at + Vector3(blob.x, blob.y, blob.z) * size, Vector3(1, 0.85, 0.9) * blob.w * size, LEAF.darkened(0.12 - 0.07 * i), 10)
	for spot: Vector3 in [Vector3(-0.35, 0.62, 0.5), Vector3(0.35, 0.75, 0.48), Vector3(0.1, 0.4, 0.86)] as Array[Vector3]:
		_flower(at + spot * size, 0.2 * size)


func _flower(at: Vector3, size: float) -> void:
	var out: Vector3 = Vector3(0, 0.6, 0.8)
	var up: Vector3 = Vector3(0, 0.8, -0.6)
	for i: int in 5:
		var a: float = TAU * i / 5
		var tip: Vector3 = Vector3.RIGHT * cos(a) + up * sin(a)
		var side: Vector3 = Vector3.RIGHT * -sin(a) + up * cos(a)
		_toys.quad(at, at + (tip * 0.75 + side * 0.5) * size, at + tip * 1.15 * size, at + (tip * 0.75 - side * 0.5) * size, [out, out, out, out], Color("f2607a"))
	_toys.ball(at + out * size * 0.15, Vector3.ONE * size * 0.5, Color("ffd766"), 6)


func _rocks(at: Vector3, size: float, color: Color, cap: Color) -> void:
	for part: Vector4 in [Vector4(0, 0.45, 0, 1.3), Vector4(0.75, 0.24, 0.35, 0.8), Vector4(-0.7, 0.18, 0.45, 0.62)] as Array[Vector4]:
		var middle: Vector3 = at + Vector3(part.x, part.y, part.z) * size
		_toys.ball(middle, Vector3(1, 0.95, 0.85) * part.w * size, color.lightened(_random.randf_range(-0.03, 0.08)), 8, 0.12, _random)
		if part.w > 1.0:
			_toys.ball(middle + Vector3(0.05, 0.4, -0.02) * size, Vector3(0.8, 0.42, 0.66) * size, cap, 8, 0.08, _random)


func _volcano(at: Vector3, size: float) -> void:
	_toys.limb(at, at + Vector3(0, 1.9, 0) * size, 1.5 * size, 0.5 * size, BASALT, 9)
	_toys.ball(at + Vector3(0, 1.88, 0) * size, Vector3(0.86, 0.2, 0.86) * size, LAVA, 9)
	for i: int in 3:
		var angle: float = 0.9 + i * 0.75
		var foot: Vector3 = Vector3(cos(angle) * 1.44, 0.12, sin(angle) * 1.44) * size
		var top: Vector3 = Vector3(cos(angle) * 0.5, 1.88, sin(angle) * 0.5) * size
		_toys.limb(at + top, at + top.lerp(foot, 0.55 + 0.2 * (i % 2)), 0.11 * size, 0.07 * size, LAVA.lightened(0.15), 5)


func _coral(at: Vector3, size: float) -> void:
	var color: Color = CORALS[_random.randi() % CORALS.size()]
	for i: int in 5:
		_branch(at + Vector3((i - 2) * 0.12, 0, 0) * size, Vector3((i - 2) * 0.28, 1, _random.randf_range(-0.2, 0.3)).normalized(), 0.55 * size, 0.085 * size, color, 2)
	_toys.ball(at + Vector3(0.55, 0.12, 0.3) * size, Vector3(0.6, 0.4, 0.5) * size, CORALS[_random.randi() % CORALS.size()].lightened(0.08), 9)


func _branch(from: Vector3, way: Vector3, reach: float, wide: float, color: Color, left: int) -> void:
	var to: Vector3 = from + way * reach
	_toys.limb(from, to, wide, wide * 0.8, color, 6)
	if left == 0:
		_toys.ball(to, Vector3.ONE * wide * 1.9, color.lightened(0.22), 6)
		return
	for side: float in [-1.0, 1.0]:
		_branch(to, (way + Vector3(side * 0.55, 0.1, _random.randf_range(-0.3, 0.3))).normalized(), reach * 0.66, wide * 0.8, color, left - 1)


func _crystal(at: Vector3, size: float) -> void:
	_rocks(at + Vector3(0, -0.1, 0), size * 0.6, STONE, GRASS["ruins"])
	for i: int in 4:
		var color: Color = CRYSTALS[i % CRYSTALS.size()]
		var way: Vector3 = Vector3((i - 1.5) * 0.32, 1, 0.12 * (i % 2)).normalized()
		var reach: float = (1.35 - absf(i - 1.4) * 0.3) * size
		var foot: Vector3 = at + Vector3((i - 1.5) * 0.25, 0.1, 0.2) * size
		_toys.limb(foot, foot + way * reach, 0.13 * size, 0.2 * size, color, 5)
		_toys.limb(foot + way * reach, foot + way * (reach + 0.35 * size), 0.2 * size, 0.0, color.lightened(0.25), 5)


func _column(at: Vector3, size: float) -> void:
	var height: float = _random.randf_range(1.3, 2.2) * size
	_toys.limb(at, at + Vector3.UP * 0.22 * size, 0.52 * size, 0.48 * size, MARBLE.darkened(0.12), 8)
	_toys.limb(at + Vector3.UP * 0.22 * size, at + Vector3.UP * height, 0.34 * size, 0.3 * size, MARBLE, 9)
	_toys.limb(at + Vector3.UP * height, at + Vector3.UP * (height + 0.2 * size), 0.42 * size, 0.46 * size, MARBLE.lightened(0.1), 8)
	_toys.ball(at + Vector3(0.2, height + 0.2 * size, 0.1), Vector3(0.6, 0.2, 0.5) * size, LEAF.lightened(0.1), 8)


func _fence(at: Vector3, size: float) -> void:
	for i: int in 3:
		_toys.limb(at + Vector3((i - 1) * 0.95, 0, 0) * size, at + Vector3((i - 1) * 0.95, 0.85, 0) * size, 0.1 * size, 0.09 * size, TRUNK.darkened(0.08))
	for height: float in [0.35, 0.65]:
		_toys.limb(at + Vector3(-1.1, height, 0.06) * size, at + Vector3(1.1, height + 0.05, 0.06) * size, 0.055 * size, 0.055 * size, TRUNK.lightened(0.08), 6)


func _starfish(at: Vector3) -> void:
	var turn: float = _random.randf() * TAU
	for layer: int in 2:
		var star: PackedVector2Array = []
		for i: int in 10:
			star.append(Vector2.from_angle(turn + TAU * i / 10) * (0.26 if i % 2 == 0 else 0.11) * (1.0 - layer * 0.25))
		_toys.patch(at + Vector3.UP * 0.02 * layer, star, Color("d96f52") if layer == 0 else Color("f3957a"))


func _shell(at: Vector3) -> void:
	var fan: PackedVector2Array = []
	for i: int in 9:
		fan.append(Vector2.from_angle(PI + PI * i / 8) * (0.2 if i % 2 == 0 else 0.175))
	fan.append(Vector2(0.05, 0.1))
	fan.append(Vector2(-0.05, 0.1))
	_toys.patch(at, fan, Color("e7a79d"))
	for i: int in fan.size():
		fan[i] *= 0.72
	_toys.patch(at + Vector3.UP * 0.02, fan, Color("fbd9cd"))
