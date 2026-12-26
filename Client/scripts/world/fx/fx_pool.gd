class_name FxPool
extends Node3D
## Kho tấm hình và hệ hạt dùng lại cho mọi hiệu ứng trận. Hết kho thì bỏ hiệu ứng đó, trận vẫn chạy đúng nhịp.

## Trần cho máy yếu (AN04 §4.3): 20 hệ hạt, 300 hạt.
const EMITTERS: int = 20
const BITS_EACH: int = 15
const SHEETS: int = 48
const BIT_PIXELS: int = 32

const GRAIN: Texture2D = preload("res://assets/models/fire_noise.tres")
## Đạn bay: bề dài so với bán kính đầu đạn.
const COMET_LONG: float = 3.0
## Luồng phun lùi ra sau thân mục tiêu chừng này mét theo tia nhìn, nên dáng mục tiêu luôn nằm trên lửa.
const BEHIND: float = -0.35
## Hình đứng vẽ trên tấm vuông, các hình đứng khác hẹp hơn một chút.
const SQUARE: PackedStringArray = ["shard"]
## Khối đặc mọc sau lưng mục tiêu, để không che nó.
const SOLID: PackedStringArray = ["shard", "rocks"]
## Ảnh hình khối nhiều khung của từng hình, nướng bằng tools/art/bake_fx.py.
const BOOKS: Dictionary[String, Texture2D] = {
	"shard": preload("res://assets/fx/crystal.png"),
	"rocks": preload("res://assets/fx/crag.png"),
}

static var _shaders: Dictionary[String, Shader] = {}
static var _bit_meshes: Array[QuadMesh] = []
static var _spark_mesh: ArrayMesh

## Hướng nhìn cố định của camera, để các tấm đứng quay mặt về người xem.
var facing: Basis = Basis.IDENTITY
## Chỗ đặt camera. Tấm hình nhích dọc tia nhìn này nên vẫn trùng khít đơn vị ở rìa sân, không trôi ra ngoài.
var eye: Vector3 = Vector3(0, 20, 28)
## Nền tối nhẹ và vũng sáng trên đất.
var dusk: FxDusk = FxDusk.new()
var _sheets: Array[MeshInstance3D] = []
var _emitters: Array[CPUParticles3D] = []
var _busy: Dictionary[Node, bool] = {}
var _random: RandomNumberGenerator = RandomNumberGenerator.new()


func _init() -> void:
	add_child(dusk)
	var quad: QuadMesh = QuadMesh.new()
	quad.size = Vector2.ONE * 2.0
	for i: int in SHEETS:
		var sheet: MeshInstance3D = MeshInstance3D.new()
		sheet.mesh = quad
		sheet.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
		sheet.material_override = ShaderMaterial.new()
		sheet.hide()
		add_child(sheet)
		_sheets.append(sheet)
	for i: int in EMITTERS:
		var emitter: CPUParticles3D = CPUParticles3D.new()
		emitter.emitting = false
		emitter.amount = BITS_EACH
		emitter.one_shot = true
		emitter.explosiveness = 1.0
		emitter.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
		emitter.color_ramp = _fade()
		emitter.scale_amount_curve = _shrink()
		add_child(emitter)
		_emitters.append(emitter)


static func shader(figure: String) -> Shader:
	if not _shaders.has(figure):
		_shaders[figure] = load(FxLibrary.SHADERS + figure + ".gdshader")
	return _shaders[figure]


## Vẽ mỗi hình một lần thật nhỏ lúc mở màn, để máy dịch shader trước và không khựng ở chiêu đầu tiên.
func warm_up(at: Vector3) -> void:
	for figure: String in FxLibrary.main().figures:
		_play(figure, Transform3D(facing * Basis.from_scale(Vector3.ONE * 0.002), at), FxLibrary.main().style("light"), 0.2)


# ── Hình ────────────────────────────────────────────────────────────────────

## Đặt hình [param figure] theo cách khai trong thư viện. [param foot] là chân, [param middle] là giữa thân đơn vị.
func place(figure: String, foot: Vector3, middle: Vector3, size: float, kind: FxLibrary.Style, seconds: float, delay: float = 0.0) -> void:
	var at: Transform3D
	if figure in SOLID:
		size *= 1.2
	match FxLibrary.main().figures[figure]:
		"ground":
			at = Transform3D(_flat(Vector3.FORWARD) * Basis.from_scale(Vector3(size, size, 1)), foot + Vector3(0, _random.randf_range(0.04, 0.08), 0))
		"standing":
			# Tấm đứng quay về camera, mép dưới chạm đất, đủ gần camera để nằm trước cả đầu đơn vị.
			var front: float = BEHIND if figure in SOLID else 0.7 + (middle.y - foot.y) * 1.5
			var broad: float = size if figure in SQUARE else size * 0.85
			at = Transform3D(facing * Basis.from_scale(Vector3(broad, size, 1)), _toward_eye(foot, front) + facing.y * size * 0.94)
		_:
			var tilt: Basis = facing * Basis(Vector3.BACK, _random.randf_range(-0.4, 0.4)) if figure != "shield" else facing
			at = Transform3D(tilt * Basis.from_scale(Vector3(size, size, 1)), _near(middle))
	_play(figure, at, kind, seconds, delay)


## Cú nổ ngả theo hướng đòn đánh, bung ra sau lưng mục tiêu nên không che nó. Tâm nổ trong ảnh nằm ở (36%, 62%), nên tấm phải dời đi cho tâm trùng [param at].
func blast(at: Vector3, way: Vector3, size: float, kind: FxLibrary.Style, seconds: float, delay: float) -> void:
	var side: float = -1.0 if way.x < 0.0 else 1.0
	var middle: Vector3 = _toward_eye(at, BEHIND) + facing.x * side * size * 0.28 + facing.y * size * 0.24
	_play("blast", Transform3D(facing * Basis.from_scale(Vector3(size * side, size, 1)), middle), kind, seconds, delay)


func beam(from: Vector3, to: Vector3, kind: FxLibrary.Style, seconds: float, delay: float) -> void:
	var way: Vector3 = to - from
	if way.length() < 0.2:
		return
	_play("beam", _between(from, to, 0.45), kind, seconds, delay)


## Hơi thở hoặc tiếng gầm loe từ miệng. [param mouth] và [param to] trả về hai đầu luồng ở từng khung, vì đầu rồng còn vươn ra và mục tiêu còn bị đẩy lùi.
func breathe(figure: String, mouth: Callable, to: Callable, half: float, kind: FxLibrary.Style, seconds: float, delay: float) -> void:
	var stand: Callable = func() -> Transform3D:
		var from: Vector3 = mouth.call()
		var end: Vector3 = to.call()
		return _between(from, end, half, BEHIND)
	_hold(_play(figure, stand.call(), kind, seconds, delay), stand, seconds, delay)


## Quầng sáng tụ ngay trước miệng, đi theo miệng tới lúc phun.
func kindle(mouth: Callable, size: float, kind: FxLibrary.Style, seconds: float, delay: float) -> void:
	var stand: Callable = func() -> Transform3D:
		var at: Vector3 = mouth.call()
		return Transform3D(facing * Basis.from_scale(Vector3(size, size, 1)), _near(at))
	_hold(_play("glow", stand.call(), kind, seconds, delay), stand, seconds, delay)


## Vòng nén ở miệng: co lại rồi bật ra đúng lúc luồng bắt đầu.
func muzzle(mouth: Callable, to: Callable, size: float, kind: FxLibrary.Style, seconds: float, delay: float) -> void:
	var stand: Callable = func() -> Transform3D:
		var from: Vector3 = mouth.call()
		return _between(from, from + ((to.call() as Vector3) - from).normalized() * size * 2.0, size)
	_hold(_play("muzzle", stand.call(), kind, seconds, delay), stand, seconds, delay)


## Hạt riêng của nguyên tố bay dọc luồng: tàn lửa, mảnh băng, đốm mực, lá...
func ride(mouth: Vector3, to: Vector3, kind: FxLibrary.Style, seconds: float) -> void:
	var way: Vector3 = to - mouth
	var emitter: CPUParticles3D = _spray(_toward_eye(mouth.lerp(to, 0.3), 0.6), way.normalized(), 14.0, way.length() / 0.45, kind, 0.5, 0.26, 0.28, seconds)
	if emitter == null:
		return
	emitter.explosiveness = 0.0
	emitter.one_shot = true
	emitter.color = kind.core


func _hold(sheet: MeshInstance3D, stand: Callable, seconds: float, delay: float) -> void:
	if sheet == null:
		return
	var follow: Tween = create_tween()
	follow.tween_interval(delay)
	follow.tween_method(func(_t: float) -> void: sheet.transform = stand.call(), 0.0, 1.0, seconds)


## Viên đạn bay cong, rời [param mouth] sau [param delay] giây và chạm đích sau thêm [param flight] giây.
func bolt(mouth: Callable, to: Vector3, size: float, kind: FxLibrary.Style, delay: float, flight: float) -> void:
	var start: Array[Vector3] = [mouth.call()]
	var orb: MeshInstance3D = _play("comet", Transform3D(facing * Basis.from_scale(Vector3.ONE * 0.001), _near(start[0])), kind, flight, delay)
	if orb == null:
		return
	var spot: Callable = func(part: float) -> Vector3:
		return start[0].lerp(to, part) + Vector3(0, sin(part * PI) * 0.7, 0)
	var fly: Tween = create_tween()
	fly.tween_interval(delay)
	var bits: Array[CPUParticles3D] = [null]
	fly.tween_callback(func() -> void:
		start[0] = mouth.call()
		_spray(start[0], (to - start[0]).normalized(), 26.0, 3.2, kind, 0.3, size * 0.45, 0.08)
		bits[0] = _shed(start[0], size, kind, flight))
	fly.tween_method(func(t: float) -> void:
		var part: float = t * t * (1.6 - 0.6 * t)
		var head: Vector3 = spot.call(part)
		var way: Vector3 = (spot.call(part + 0.02) as Vector3) - (spot.call(part - 0.02) as Vector3)
		if way.length() < 0.001:
			return
		# Đuôi dài dần theo quãng đã bay, không thò ra sau miệng.
		var long: float = minf(size * COMET_LONG, size * 1.2 + head.distance_to(start[0]) * 0.5)
		var turned: Basis = _along(way.normalized())
		if bits[0] != null:
			bits[0].position = _near(head)
		(orb.material_override as ShaderMaterial).set_shader_parameter(&"reach", long / size)
		orb.transform = Transform3D(turned * Basis.from_scale(Vector3(long, size, 1)), _near(head) - turned.x * (long - size)), 0.0, 1.0, flight)


# ── Hạt ─────────────────────────────────────────────────────────────────────

## Hạt rơi lại dọc đường bay của viên đạn.
func _shed(at: Vector3, size: float, kind: FxLibrary.Style, flight: float) -> CPUParticles3D:
	var emitter: CPUParticles3D = _spray(at, Vector3.UP, 60.0, 0.5, kind, flight, size * 0.5, size * 0.25, flight)
	if emitter != null:
		emitter.explosiveness = 0.0
	return emitter


## Hạt văng khỏi chỗ trúng theo [param way], hướng của đòn đánh.
func splash(at: Vector3, way: Vector3, kind: FxLibrary.Style, strength: float, seconds: float) -> void:
	_spray(at, way + Vector3.UP * 0.7, 48.0, 4.2 * strength, kind, seconds, 0.42 * strength, 0.2)


## Tia lửa kéo vệt, bắn nhanh khỏi chỗ trúng rồi rơi cong xuống.
func sparks(at: Vector3, way: Vector3, kind: FxLibrary.Style, strength: float, seconds: float) -> void:
	var emitter: CPUParticles3D = _spray(at, way * 0.6 + Vector3.UP, 75.0, 8.5 * strength, kind, seconds, 1.0 * strength, 0.15)
	if emitter == null:
		return
	emitter.mesh = spark_mesh()
	emitter.angle_min = 0.0
	emitter.angle_max = 0.0
	emitter.particle_flag_align_y = true
	emitter.gravity = Vector3(0, -13.0, 0)
	emitter.color = kind.core


## Hạt từ xung quanh hút vào thân lúc lấy đà.
func gather(at: Vector3, radius: float, kind: FxLibrary.Style, seconds: float) -> void:
	var emitter: CPUParticles3D = _spray(at, Vector3.UP, 0.0, 0.0, kind, seconds, 0.36, radius * 1.3)
	if emitter != null:
		emitter.emission_shape = CPUParticles3D.EMISSION_SHAPE_SPHERE_SURFACE
		emitter.gravity = Vector3.ZERO
		# Vừa đủ để hạt tới tâm khi hết giờ: s = a·t²/2.
		emitter.radial_accel_min = -radius * 2.6 / (seconds * seconds)
		emitter.radial_accel_max = emitter.radial_accel_min


## Hạt bay lên quanh người, dùng cho hồi máu và tăng sức.
func rise(at: Vector3, kind: FxLibrary.Style, seconds: float) -> void:
	_spray(at, Vector3.UP, 8.0, 1.6, kind, seconds, 0.46, 0.75)


## Hạt tung sát đất theo vòng, dùng cho cú nện và lúc gục.
func dust(at: Vector3, radius: float, kind: FxLibrary.Style, seconds: float) -> void:
	_spray(at + Vector3(0, 0.15, 0), Vector3.UP, 65.0, 3.0, kind, seconds, 0.45, radius)


## [param extra] là thời gian giữ thêm hệ hạt nếu nó nhả dần. Mặc định mọi hạt tung ra một lần. Phun dần sẽ để lộ những hạt chưa tới lượt ở gốc.
func _spray(at: Vector3, way: Vector3, spread: float, speed: float, kind: FxLibrary.Style, seconds: float, size: float, radius: float, extra: float = 0.0) -> CPUParticles3D:
	var emitter: CPUParticles3D = _take(_emitters) as CPUParticles3D
	if emitter == null:
		return null
	size *= kind.knobs["bits"]
	emitter.mesh = bit_mesh(kind.bit)
	emitter.explosiveness = 1.0
	emitter.particle_flag_align_y = false
	emitter.lifetime = maxf(seconds, 0.05)
	emitter.direction = way
	emitter.spread = spread
	emitter.initial_velocity_min = speed * 0.4
	emitter.initial_velocity_max = speed
	emitter.gravity = Vector3(0, kind.pull, 0)
	emitter.radial_accel_min = 0.0
	emitter.radial_accel_max = 0.0
	# Dấu cộng và mũi tên phải đứng thẳng để đọc được.
	var turn: float = 0.0 if kind.bit >= FxLibrary.Bit.PLUS else 180.0
	emitter.angle_min = -turn
	emitter.angle_max = turn
	# Nhiều hạt nhỏ, vài hạt to, để không đều như chấm bi.
	emitter.scale_amount_min = size * 0.25
	emitter.scale_amount_max = size
	emitter.emission_shape = CPUParticles3D.EMISSION_SHAPE_SPHERE
	emitter.emission_sphere_radius = radius
	emitter.color = kind.color.lerp(kind.core, 0.35)
	emitter.position = at
	emitter.restart()
	var done: Tween = create_tween()
	done.tween_interval(seconds + extra + 0.05)
	done.tween_callback(_give.bind(emitter))
	return emitter


# ── Kho ─────────────────────────────────────────────────────────────────────

func _play(figure: String, at: Transform3D, kind: FxLibrary.Style, seconds: float, delay: float = 0.0) -> MeshInstance3D:
	var sheet: MeshInstance3D = _take(_sheets) as MeshInstance3D
	if sheet == null:
		return null
	sheet.transform = at
	var material: ShaderMaterial = sheet.material_override
	material.shader = shader(figure)
	material.set_shader_parameter(&"color", kind.color)
	material.set_shader_parameter(&"core", kind.core)
	if BOOKS.has(figure):
		material.set_shader_parameter(&"book", BOOKS[figure])
	for knob: String in kind.knobs:
		material.set_shader_parameter(knob, kind.knobs[knob])
	material.set_shader_parameter(&"rough", kind.rough)
	material.set_shader_parameter(&"form", kind.form)
	material.set_shader_parameter(&"grain", GRAIN)
	material.set_shader_parameter(&"seed", _random.randf())
	material.set_shader_parameter(&"t", 0.0)
	var run: Tween = create_tween()
	if delay > 0.0:
		# Đợi tới lượt thì chưa vẽ.
		sheet.hide()
		run.tween_interval(delay)
		run.tween_callback(sheet.show)
	run.tween_method(func(t: float) -> void: material.set_shader_parameter(&"t", t), 0.0, 1.0, seconds)
	run.tween_callback(_give.bind(sheet))
	return sheet


func _take(from: Array) -> Node3D:
	for node: Node3D in from:
		if not _busy.has(node):
			_busy[node] = true
			node.show()
			return node
	return null


## Hệ hạt không ẩn đi: vừa hiện lại thì khung đầu còn vẽ dữ liệu cũ. Khi không phun nó cũng không vẽ gì.
func _give(node: Node3D) -> void:
	if node is MeshInstance3D:
		node.hide()
	_busy.erase(node)


func busy_count() -> int:
	return _busy.size()


## Đưa tấm hình về phía camera một chút để không chìm vào thân đơn vị.
func _near(at: Vector3) -> Vector3:
	return _toward_eye(at, 1.1)


func _toward_eye(at: Vector3, step: float) -> Vector3:
	return at.move_toward(eye, step)


## Tấm nối hai điểm, quay mặt về camera, nửa bề cao [param half].
## [param step] là quãng nhích về phía camera, âm là lùi ra sau.
func _between(from: Vector3, to: Vector3, half: float, step: float = 1.1) -> Transform3D:
	var near: Vector3 = _toward_eye(from, step)
	var far: Vector3 = _toward_eye(to, step)
	var way: Vector3 = far - near
	if way.length() < 0.2:
		return Transform3D(facing * Basis.from_scale(Vector3.ONE * 0.001), near)
	return Transform3D(_along(way.normalized()) * Basis.from_scale(Vector3(way.length() / 2.0, half, 1)), (near + far) / 2.0)


## Trục X theo [param way], mặt tấm quay về camera nhiều nhất có thể.
func _along(way: Vector3) -> Basis:
	var up: Vector3 = facing.z.cross(way).normalized()
	return Basis(way, up, way.cross(up))


## Tấm nằm trên đất, cạnh trên hướng theo [param way].
static func _flat(way: Vector3) -> Basis:
	return Basis(way.cross(Vector3.UP).normalized(), way, Vector3.UP)


static func _fade() -> Gradient:
	var out: Gradient = Gradient.new()
	out.offsets = PackedFloat32Array([0.0, 0.55, 1.0])
	out.colors = PackedColorArray([Color.WHITE, Color.WHITE, Color(1, 1, 1, 0)])
	return out


static func _shrink() -> Curve:
	var out: Curve = Curve.new()
	out.add_point(Vector2(0, 0.5))
	out.add_point(Vector2(0.15, 1))
	out.add_point(Vector2(1, 0.2))
	return out


## Thoi mảnh nằm dọc trục Y, nhìn hướng nào cũng ra một vệt sáng.
static func spark_mesh() -> ArrayMesh:
	if _spark_mesh == null:
		var draw: SurfaceTool = SurfaceTool.new()
		draw.begin(Mesh.PRIMITIVE_TRIANGLES)
		const WIDE: float = 0.028
		for i: int in 3:
			var one: Vector3 = Vector3(sin(i * TAU / 3.0), 0, cos(i * TAU / 3.0)) * WIDE + Vector3(0, 0.12, 0)
			var two: Vector3 = Vector3(sin((i + 1) * TAU / 3.0), 0, cos((i + 1) * TAU / 3.0)) * WIDE + Vector3(0, 0.12, 0)
			for corner: Vector3 in [one, two, Vector3(0, 0.24, 0), two, one, Vector3(0, -0.42, 0)] as Array[Vector3]:
				draw.add_vertex(corner)
		var paint: StandardMaterial3D = StandardMaterial3D.new()
		paint.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
		paint.cull_mode = BaseMaterial3D.CULL_DISABLED
		paint.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
		paint.vertex_color_use_as_albedo = true
		draw.set_material(paint)
		_spark_mesh = draw.commit()
	return _spark_mesh


static func bit_mesh(id: FxLibrary.Bit) -> QuadMesh:
	if _bit_meshes.is_empty():
		for i: int in FxLibrary.Bit.size():
			var material: StandardMaterial3D = StandardMaterial3D.new()
			material.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
			material.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
			material.billboard_mode = BaseMaterial3D.BILLBOARD_PARTICLES
			material.billboard_keep_scale = true
			material.vertex_color_use_as_albedo = true
			material.albedo_texture = ImageTexture.create_from_image(_draw_bit(i as FxLibrary.Bit))
			var mesh: QuadMesh = QuadMesh.new()
			mesh.material = material
			_bit_meshes.append(mesh)
	return _bit_meshes[id]


## Vẽ dạng hạt trắng, viền mềm; màu do hệ hạt nhuộm.
static func _draw_bit(id: FxLibrary.Bit) -> Image:
	var image: Image = Image.create_empty(BIT_PIXELS, BIT_PIXELS, false, Image.FORMAT_RGBA8)
	for y: int in BIT_PIXELS:
		for x: int in BIT_PIXELS:
			var p: Vector2 = (Vector2(x, y) + Vector2.ONE * 0.5) / BIT_PIXELS * 2.0 - Vector2.ONE
			# Số dương là nằm trong hình.
			var depth: float = 0.0
			match id:
				FxLibrary.Bit.DOT:
					depth = 0.85 - p.length()
				FxLibrary.Bit.SHARD:
					depth = 0.85 - absf(p.y) - absf(p.x) * 2.2
				FxLibrary.Bit.DROP:
					depth = 0.6 - Vector2(p.x * lerpf(2.4, 1.0, (p.y + 1.0) / 2.0), p.y - 0.25 if p.y > 0.25 else (p.y - 0.25) * 0.5).length()
				FxLibrary.Bit.LEAF:
					depth = 1.05 - Vector2(absf(p.x) + 0.62, p.y * 0.95).length()
				FxLibrary.Bit.PUFF:
					# Cụm hơi: ba khối mềm chồng nhau.
					for lobe: Vector3 in [Vector3(-0.25, 0.12, 0.6), Vector3(0.28, 0.05, 0.55), Vector3(0.0, -0.25, 0.5)] as Array[Vector3]:
						depth = maxf(depth, pow(maxf(0.0, 1.0 - Vector2(p.x - lobe.x, p.y - lobe.y).length() / lobe.z), 1.3) * 0.14)
				FxLibrary.Bit.BUBBLE:
					depth = maxf(0.12 - absf(p.length() - 0.72), 0.1 - (p - Vector2(-0.3, -0.32)).length() * 0.5)
				FxLibrary.Bit.PLUS:
					depth = maxf(minf(0.24 - absf(p.x), 0.8 - absf(p.y)), minf(0.24 - absf(p.y), 0.8 - absf(p.x)))
				FxLibrary.Bit.ARROW:
					depth = 0.2 - absf(absf(p.x) * 0.9 - p.y - (0.5 if p.y < 0.0 else -0.1))
					depth = minf(depth, 0.75 - absf(p.x))
			image.set_pixel(x, y, Color(1, 1, 1, clampf(depth * 12.0, 0.0, 1.0)))
	return image
