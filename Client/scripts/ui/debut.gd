class_name Debut
extends Control
## Sân khấu của lần đầu có một loài rồng (AN12 §8.2): trời mang màu nguyên tố, hạt nguyên tố bị hút vào trứng,
## vỏ vỡ văng ra, rồi cảnh riêng của nguyên tố mọc lên sau lưng rồng. Chỉ để ngắm, không quyết định gì.
## Mọi hình là hàm của [member clock] nên tua, đứng yên hay chụp ở giây nào cũng ra đúng một hình.

## Các mốc tính bằng giây; [HatchReveal] dựng trứng, rồng và chữ theo cùng những mốc này.
const BURST: float = 2.3
const COLOUR: float = 3.05
const ROAR: float = 3.7
const ADMIRED: float = 5.3
## Từ đây trở đi chỉ còn cảnh lay nhẹ.
const CALM: float = 6.0
const FLASH: float = 0.3
const WAVE: float = 0.75
const MOTES: int = 44
## Máy yếu chỉ rắc chừng này hạt.
const FEW_MOTES: int = 18
const SHARDS: int = 14
## Đỉnh, đáy và nửa bề ngang của vỏ trong ảnh trứng, theo phần của cạnh ảnh.
const SHELL := Rect2(0.2, 0.12, 0.6, 0.8)
## Mặt đất dưới chân rồng, tính từ giữa sân khấu.
const GROUND: float = 190.0

enum Shape { FLAME, LEAF, ROCK, BOLT, DROP, CRYSTAL, GUST, PETAL, CRESCENT }

## Một nguyên tố trông ra sao: ba màu trời, hình của cảnh và của hạt, và cách chúng đứng.
## "fan" là mọc từ đất sau lưng rồng, "halo" là xếp thành vòng quanh rồng.
class Look:
	var deep: Color
	var body: Color
	var bright: Color
	var shape: Shape
	var halo: bool
	## Hạt trôi về đâu sau khi vỡ: âm là bay lên, dương là rơi xuống (điểm mỗi giây).
	var drift: float

	func _init(deep_: String, body_: String, bright_: String, shape_: Shape, halo_: bool, drift_: float) -> void:
		deep = Color(deep_)
		body = Color(body_)
		bright = Color(bright_)
		shape = shape_
		halo = halo_
		drift = drift_

static var LOOKS: Dictionary[String, Look] = {
	"fire": Look.new("45140f", "d9541f", "ffc24d", Shape.FLAME, false, -70.0),
	"wood": Look.new("17381f", "5ba84a", "dcf07a", Shape.LEAF, false, 45.0),
	"earth": Look.new("3a2414", "b07a3e", "f3d08a", Shape.ROCK, false, 60.0),
	"lightning": Look.new("221347", "7a4fe0", "ffe45e", Shape.BOLT, true, -25.0),
	"water": Look.new("0c2f5c", "2e86de", "b4eeff", Shape.DROP, false, 80.0),
	"ice": Look.new("17405f", "6db9e0", "f0fbff", Shape.CRYSTAL, false, 40.0),
	"wind": Look.new("12423c", "4fb58c", "e2f9d6", Shape.GUST, true, -15.0),
	"light": Look.new("5a3a10", "f0b03a", "fff3b8", Shape.PETAL, true, -35.0),
	"dark": Look.new("140d26", "5b3f96", "d79cff", Shape.CRESCENT, true, -30.0),
}

static var _meshes: Dictionary[int, ArrayMesh] = {}

## Giây trong cảnh. [HatchReveal] kéo tới [constant CALM], sau đó tự trôi tiếp.
var clock: float = 0.0:
	set(value):
		clock = value
		_paint()
## Giữa sân khấu, theo toạ độ của lớp này.
var heart: Vector2:
	set(value):
		heart = value
		_paint()

var _look: Look
var _egg: Texture2D
var _sky: ColorRect = ColorRect.new()
var _paper: ShaderMaterial = ShaderMaterial.new()
var _scenery: Node2D = Node2D.new()
var _dust: MultiMeshInstance2D = MultiMeshInstance2D.new()
var _shell: Node2D = Node2D.new()
var _shards: Array[PackedVector2Array] = []
## Bốn số ngẫu nhiên cố định cho mỗi hạt.
var _seeds: Array[Vector4] = []


## [param rare] là ánh sáng của bậc hiếm; bậc thường thì để trong suốt.
func _init(species_id: String, element: String, rare: Color) -> void:
	mouse_filter = Control.MOUSE_FILTER_IGNORE
	_look = LOOKS.get(element, LOOKS["light"])
	_egg = Art.egg(species_id)
	_sky.mouse_filter = Control.MOUSE_FILTER_IGNORE
	_paper.shader = preload("res://shaders/debut_sky.gdshader")
	_paper.set_shader_parameter(&"deep", _look.deep)
	_paper.set_shader_parameter(&"body", _look.body)
	_paper.set_shader_parameter(&"bright", _look.bright)
	# Tím trộn vàng ra màu xám đất, nên sét dùng đĩa tím nhạt.
	_paper.set_shader_parameter(&"disc", Color("b9a4ff") if _look.shape == Shape.BOLT else _look.body.lerp(_look.bright, 0.6))
	_paper.set_shader_parameter(&"second", rare if rare.a > 0.0 else _look.body)
	_sky.material = _paper
	add_child(_sky)
	add_child(_scenery)
	add_child(_shell)
	add_child(_dust)
	_scenery.draw.connect(_draw_scenery)
	_shell.draw.connect(_draw_shell)
	# Cùng một loài luôn ra mắt giống nhau.
	var dice: RandomNumberGenerator = RandomNumberGenerator.new()
	dice.seed = hash(species_id)
	var few: bool = PaceKeeper.level(Settings.quality, PaceKeeper.memory()) == PaceKeeper.LOW
	for i: int in FEW_MOTES if few else MOTES:
		_seeds.append(Vector4(dice.randf(), dice.randf(), dice.randf(), dice.randf()))
	var many: MultiMesh = MultiMesh.new()
	many.mesh = mesh_of(_look.shape)
	many.use_colors = true
	many.instance_count = _seeds.size()
	_dust.multimesh = many
	for i: int in SHARDS:
		_shards.append(_shard(i, dice))


func _ready() -> void:
	UiKit.fill(self)
	UiKit.fill(_sky)
	resized.connect(_paint)
	_paint()


## Màu vệt sáng chạy trên thân lúc rồng lên màu.
func rim() -> Color:
	return _look.bright


## Sau màn chính thì cảnh sống tiếp; Giảm chuyển động thì đứng yên.
func _process(delta: float) -> void:
	if clock >= CALM and not Settings.reduced_motion:
		clock += delta


## Rồng còn là bóng đen thì nền sau lưng phải sáng để thấy dáng.
func _paint() -> void:
	if not is_inside_tree():
		return
	var since: float = clock - BURST
	_paper.set_shader_parameter(&"extent", size)
	_paper.set_shader_parameter(&"heart", heart)
	_paper.set_shader_parameter(&"turn", clock * 0.1)
	_paper.set_shader_parameter(&"lit", smoothstep(0.0, 0.35, since) if since >= 0.0 else _heat())
	_paper.set_shader_parameter(&"flash", 0.0 if since < 0.0 else 0.7 * (1.0 - smoothstep(0.0, FLASH, since)))
	# Vòng thứ nhất khi vỏ vỡ, vòng thứ hai khi rồng cất tiếng.
	var wave: float = since if clock < ROAR else clock - ROAR
	var run: float = clampf(wave / WAVE, 0.0, 1.0)
	_paper.set_shader_parameter(&"wave", 80.0 + 900.0 * ease(run, 0.55))
	_paper.set_shader_parameter(&"wave_width", 26.0 * (1.0 - run) if run > 0.0 else 0.0)
	_scatter()
	_scenery.queue_redraw()
	if since < 1.5 or _shell.visible:
		_shell.visible = since >= 0.0 and since < 1.4
		_shell.queue_redraw()


## Trước khi vỡ, trời ấm dần và phập phồng như nhịp tim, mỗi lúc một nhanh.
func _heat() -> float:
	var near: float = clampf(clock / BURST, 0.0, 1.0)
	return near * near * 0.3 + 0.07 * near * (0.5 + 0.5 * sin(TAU * (1.2 * clock + 0.5 * clock * clock)))


# ── Cảnh của nguyên tố ──────────────────────────────────────────────────────

func _draw_scenery() -> void:
	var since: float = clock - BURST
	if since <= 0.0:
		return
	# Rồng cất tiếng thì cả cảnh giật ra một nhịp.
	var cry: float = clock - ROAR
	var kick: float = 0.12 * exp(-cry * 5.0) * sin(minf(cry * 14.0, PI)) if cry > 0.0 else 0.0
	if _look.halo:
		_draw_halo(since, 1.0 + kick)
	else:
		_draw_fan(since, 1.0 + kick)


## Hai hàng mọc từ đất, toả ra hai bên; hàng sau cao hơn và tối hơn.
func _draw_fan(since: float, kick: float) -> void:
	var mesh: ArrayMesh = mesh_of(_look.shape)
	for back: bool in [true, false]:
		# Tia nước cong về một phía nên không đứng giữa được.
		var count: int = 7 if back and _look.shape != Shape.DROP else 6
		for i: int in count:
			var side: float = (i / (count - 1.0)) * 2.0 - 1.0
			# Hàng trước chừa chỗ giữa cho rồng.
			if not back:
				side = signf(side) * lerpf(0.5, 1.0, absf(side))
			var grown: float = _spring((since - 0.05 - absf(side) * 0.22 - (0.0 if back else 0.12)) / 0.5)
			if grown <= 0.0:
				continue
			var sway: float = sin(clock * (2.1 if _look.shape == Shape.FLAME else 1.1) + i * 1.9)
			var rigid: bool = _look.shape == Shape.ROCK or _look.shape == Shape.CRYSTAL
			var tall: float = (330.0 - 90.0 * absf(side) if back else 190.0 - 50.0 * absf(side)) * (1.0 + 0.12 * sin(i * 2.7))
			if _look.shape == Shape.FLAME or _look.shape == Shape.DROP:
				tall *= 1.0 + 0.07 * sway
			var lean: float = side * (0.62 if back else 0.75) + (0.0 if rigid else sway * 0.04)
			var foot: Vector2 = heart + Vector2(side * (250.0 if back else 330.0), GROUND + (0.0 if back else 26.0))
			var broad: float = tall * (0.62 if back else 0.7)
			var tint: Color = _look.body.lerp(Color.WHITE, 0.45) if back else Color.WHITE
			var flip: float = -1.0 if side < 0.0 else 1.0
			var place := Transform2D(lean, Vector2(broad * flip, tall * grown * kick), 0.0, foot)
			_scenery.draw_mesh(mesh, null, place, tint)


## Vòng hình quanh rồng, gốc quay vào trong, xoay chậm; hai vòng ngược chiều nhau.
func _draw_halo(since: float, kick: float) -> void:
	var mesh: ArrayMesh = mesh_of(_look.shape)
	for back: bool in [true, false]:
		var count: int = 12 if back else 8
		for i: int in count:
			var grown: float = _spring((since - 0.04 * i * 12.0 / count - (0.1 if back else 0.0)) / 0.45)
			if grown <= 0.0:
				continue
			var angle: float = TAU * i / count + (clock * 0.09 if back else -clock * 0.13)
			var far: float = (262.0 if back else 205.0) * kick
			var long: float = (150.0 if back else 105.0) * grown
			var tint: Color = _look.body.lerp(Color.WHITE, 0.45) if back and _look.shape != Shape.BOLT else Color.WHITE
			if _look.shape == Shape.BOLT:
				# Sét chập chờn từng tia, không bao giờ chớp cả vòng cùng lúc.
				long *= 0.82 + 0.18 * sin(clock * 3.0 + i * 2.4)
			var turn: float = angle + PI / 2 + (0.95 if _look.shape == Shape.GUST or _look.shape == Shape.CRESCENT else 0.0)
			var place := Transform2D(turn, Vector2(long * 0.75, long), 0.0, heart + Vector2.from_angle(angle) * far)
			_scenery.draw_mesh(mesh, null, place, tint)


# ── Hạt ─────────────────────────────────────────────────────────────────────

func _scatter() -> void:
	for i: int in _seeds.size():
		var luck: Vector4 = _seeds[i]
		_dust.multimesh.set_instance_transform_2d(i, _gather(luck) if clock < BURST else _drift(luck))
		_dust.multimesh.set_instance_color(i, Color.WHITE)


## Trước khi vỡ: xoáy từ ngoài vào trứng, càng gần lúc vỡ càng dồn dập.
func _gather(luck: Vector4) -> Transform2D:
	var start: float = luck.x * 1.5
	var run: float = (clock - 0.15 - start) / lerpf(0.75, 0.5, luck.x)
	if run <= 0.0 or run >= 1.0:
		return Transform2D(0.0, Vector2.ZERO, 0.0, heart)
	var far: float = lerpf(330.0 + 240.0 * luck.y, 30.0, run * run)
	var angle: float = TAU * luck.z + run * 1.9
	var wide: float = lerpf(26.0, 44.0, luck.w) * sin(run * PI)
	return Transform2D(angle - PI / 2, Vector2(wide * 0.8, wide), 0.0, heart + Vector2(0, 20) + Vector2.from_angle(angle) * far)


## Sau khi vỡ: bung ra khắp màn rồi trôi theo nết của nguyên tố, ra khỏi mép này thì vào lại mép kia.
func _drift(luck: Vector4) -> Transform2D:
	var since: float = clock - BURST
	var reach: Vector2 = Vector2.from_angle(TAU * luck.z) * lerpf(180.0, 760.0, luck.y)
	var at: Vector2 = heart + reach * (1.0 - exp(-since * 3.2))
	at.y += _look.drift * lerpf(0.5, 1.3, luck.w) * since
	at.x += sin(since * lerpf(0.6, 1.4, luck.x) + luck.y * TAU) * 26.0
	at = Vector2(fposmod(at.x + 50.0, size.x + 100.0) - 50.0, fposmod(at.y + 50.0, size.y + 100.0) - 50.0)
	# Hạt nhỏ dần khi lại gần rồng để không che mặt nó.
	var clear: float = smoothstep(150.0, 270.0, at.distance_to(heart)) if since > 0.5 else 1.0
	var wide: float = lerpf(20.0, 46.0, luck.w * luck.w) * minf(since * 8.0, 1.0) * clear
	var spin: float = since * lerpf(-1.2, 1.2, luck.x) if _look.drift > 0.0 else sin(since * 1.5 + luck.x * TAU) * 0.4
	return Transform2D(spin, Vector2(wide * 0.8, wide), 0.0, at)


# ── Vỏ trứng ────────────────────────────────────────────────────────────────

## Mảnh vỏ là một miếng của chính ảnh trứng, nên trứng loài nào vỡ ra màu loài ấy.
func _shard(i: int, dice: RandomNumberGenerator) -> PackedVector2Array:
	var from: float = TAU * i / SHARDS
	var to: float = TAU * (i + 1) / SHARDS
	var out: PackedVector2Array = []
	for corner: Vector2 in [Vector2(from, 0.98), Vector2(to, 0.98), Vector2(to, 0.5), Vector2((from + to) / 2, dice.randf_range(0.2, 0.38)), Vector2(from, 0.5)] as Array[Vector2]:
		out.append(SHELL.get_center() + Vector2.from_angle(corner.x) * SHELL.size / 2 * corner.y)
	return out


func _draw_shell() -> void:
	var since: float = clock - BURST
	if _egg == null or since < 0.0:
		return
	const SIDE: float = 330.0
	for i: int in _shards.size():
		var middle: Vector2 = Vector2.ZERO
		for corner: Vector2 in _shards[i]:
			middle += corner / _shards[i].size()
		var away: Vector2 = (middle - SHELL.get_center()).normalized()
		var at: Vector2 = heart + (middle - Vector2.ONE / 2) * SIDE
		at += away * (560.0 + 60.0 * (i % 4)) * (1.0 - exp(-since * 2.6)) + Vector2(0, 620.0 * since * since - 130.0 * since)
		var pose := Transform2D(since * (5.0 if i % 2 == 0 else -4.0), Vector2.ONE * SIDE * (1.0 - 0.35 * since), 0.0, at)
		var points: PackedVector2Array = []
		for corner: Vector2 in _shards[i]:
			points.append(pose * (corner - middle))
		_shell.draw_colored_polygon(points, Color.WHITE, _shards[i], _egg)


# ── Hình khối ───────────────────────────────────────────────────────────────

## Nảy quá một chút rồi về đúng cỡ.
static func _spring(run: float) -> float:
	var t: float = clampf(run, 0.0, 1.0) - 1.0
	return 0.0 if run <= 0.0 else 1.0 + 2.7 * t * t * t + 1.7 * t * t


## Hình đất sét của mỗi nguyên tố: chân ở (0, 0), ngọn ở (0, −1), viền sẫm, mảng chính, mảng tối và mảng sáng.
## Dựng một lần rồi giữ, mỗi khung hình không phải chia tam giác lại.
static func mesh_of(shape: Shape) -> ArrayMesh:
	if _meshes.has(shape):
		return _meshes[shape]
	var look: Look = null
	for one: Look in LOOKS.values():
		if one.shape == shape:
			look = one
	var body: Color = look.body.lerp(look.bright, 0.3)
	var layers: Array = []
	match shape:
		Shape.FLAME:
			var tongue: PackedVector2Array = [Vector2(-0.2, 0), Vector2(-0.36, -0.2), Vector2(-0.34, -0.42), Vector2(-0.2, -0.6), Vector2(-0.19, -0.44), Vector2(-0.06, -0.66), Vector2(0.1, -1), Vector2(0.13, -0.68), Vector2(0.25, -0.5), Vector2(0.28, -0.64), Vector2(0.37, -0.36), Vector2(0.33, -0.15), Vector2(0.2, 0)]
			layers = [[tongue, Color("e8572a")], [_shrunk(tongue, 0.68), Color("ff9a35")], [_shrunk(tongue, 0.38), Color("ffe08a")]]
		Shape.LEAF:
			layers = [
				[PackedVector2Array([Vector2(0, 0), Vector2(-0.2, -0.16), Vector2(-0.31, -0.4), Vector2(-0.24, -0.68), Vector2(0, -1), Vector2(0.24, -0.68), Vector2(0.31, -0.4), Vector2(0.2, -0.16)]), body],
				[PackedVector2Array([Vector2(0, 0), Vector2(0, -1), Vector2(0.24, -0.68), Vector2(0.31, -0.4), Vector2(0.2, -0.16)]), body.darkened(0.2)],
				[PackedVector2Array([Vector2(-0.018, -0.03), Vector2(-0.018, -0.86), Vector2(0.018, -0.86), Vector2(0.018, -0.03)]), look.bright],
			]
		Shape.ROCK:
			layers = [
				[PackedVector2Array([Vector2(-0.34, 0), Vector2(-0.4, -0.34), Vector2(-0.22, -0.78), Vector2(0.04, -1), Vector2(0.27, -0.72), Vector2(0.4, -0.28), Vector2(0.34, 0)]), body],
				[PackedVector2Array([Vector2(0.06, 0), Vector2(0.1, -0.5), Vector2(0.04, -1), Vector2(0.27, -0.72), Vector2(0.4, -0.28), Vector2(0.34, 0)]), body.darkened(0.25)],
				[PackedVector2Array([Vector2(-0.22, -0.78), Vector2(0.04, -1), Vector2(0.1, -0.5), Vector2(-0.12, -0.58)]), look.bright],
			]
		Shape.CRYSTAL:
			layers = [
				[PackedVector2Array([Vector2(-0.15, 0), Vector2(-0.24, -0.62), Vector2(0, -1), Vector2(0.24, -0.62), Vector2(0.15, 0)]), body],
				[PackedVector2Array([Vector2(0.03, 0), Vector2(0.07, -0.56), Vector2(0, -1), Vector2(0.24, -0.62), Vector2(0.15, 0)]), body.darkened(0.2)],
				[PackedVector2Array([Vector2(-0.24, -0.62), Vector2(0, -1), Vector2(0.07, -0.56)]), look.bright],
			]
		Shape.BOLT:
			layers = [
				[PackedVector2Array([Vector2(0.06, 0), Vector2(-0.25, -0.44), Vector2(-0.05, -0.44), Vector2(-0.12, -1), Vector2(0.25, -0.54), Vector2(0.05, -0.54)]), look.bright],
				[PackedVector2Array([Vector2(-0.12, -1), Vector2(-0.05, -0.44), Vector2(0.0, -0.5), Vector2(0.0, -0.76)]), Color.WHITE],
			]
		Shape.DROP:
			var jet: PackedVector2Array = [Vector2(-0.24, 0), Vector2(-0.2, -0.4), Vector2(-0.02, -0.72), Vector2(0.22, -0.92), Vector2(0.4, -0.94), Vector2(0.48, -0.8), Vector2(0.38, -0.68), Vector2(0.26, -0.7), Vector2(0.2, -0.5), Vector2(0.24, 0)]
			layers = [
				[jet, body],
				[PackedVector2Array([Vector2(0.06, 0), Vector2(0.05, -0.42), Vector2(0.2, -0.68), Vector2(0.26, -0.7), Vector2(0.2, -0.5), Vector2(0.24, 0)]), body.darkened(0.22)],
				[PackedVector2Array([Vector2(-0.02, -0.72), Vector2(0.22, -0.92), Vector2(0.4, -0.94), Vector2(0.48, -0.8), Vector2(0.38, -0.68), Vector2(0.36, -0.8), Vector2(0.22, -0.8)]), Color.WHITE],
			]
		Shape.GUST, Shape.CRESCENT:
			# Lưỡi gió mảnh và đuôi dài, trăng khuyết thì dày bụng.
			var thick: float = 0.17 if shape == Shape.GUST else 0.3
			layers = [[_moon(0.5, thick), body], [_moon(0.5, thick * 0.5), look.bright]]
		Shape.PETAL:
			layers = [
				[PackedVector2Array([Vector2(-0.1, 0), Vector2(-0.24, -0.5), Vector2(0, -1), Vector2(0.24, -0.5), Vector2(0.1, 0)]), body],
				[PackedVector2Array([Vector2(-0.05, -0.06), Vector2(-0.13, -0.5), Vector2(0, -0.84), Vector2(0.13, -0.5), Vector2(0.05, -0.06)]), look.bright],
			]
	_meshes[shape] = _build(layers, look.deep)
	return _meshes[shape]


## Trăng khuyết từ (0, 0) tới (0, −1), bụng về bên trái.
static func _moon(bulge: float, thick: float) -> PackedVector2Array:
	const STEPS: int = 9
	var out: PackedVector2Array = []
	for i: int in STEPS + 1:
		var t: float = float(i) / STEPS
		out.append(Vector2(-sin(t * PI) * bulge * 0.7, -t))
	for i: int in range(STEPS - 1, 0, -1):
		var t: float = float(i) / STEPS
		out.append(Vector2(-sin(t * PI) * (bulge * 0.7 - thick), -t))
	return out


## Cùng dáng, nhỏ hơn quanh chân hình.
static func _shrunk(points: PackedVector2Array, share: float) -> PackedVector2Array:
	var out: PackedVector2Array = []
	for point: Vector2 in points:
		out.append(point * share + Vector2(0, -0.03))
	return out


static func _build(layers: Array, ink: Color) -> ArrayMesh:
	var places: PackedVector2Array = []
	var tints: PackedColorArray = []
	var rims: Array[PackedVector2Array] = Geometry2D.offset_polygon(layers[0][0], 0.028, Geometry2D.JOIN_ROUND)
	var all: Array = [[rims[0], ink.lerp(layers[0][1], 0.25)]]
	all.append_array(layers)
	for layer: Array in all:
		var points: PackedVector2Array = layer[0]
		for index: int in Geometry2D.triangulate_polygon(points):
			places.append(points[index])
			tints.append(layer[1])
	var parts: Array = []
	parts.resize(Mesh.ARRAY_MAX)
	parts[Mesh.ARRAY_VERTEX] = places
	parts[Mesh.ARRAY_COLOR] = tints
	var mesh: ArrayMesh = ArrayMesh.new()
	mesh.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, parts)
	return mesh
