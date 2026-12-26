class_name FxPool
extends Node3D
## Kho tấm hình và hệ hạt dùng lại cho mọi hiệu ứng trận. Hết kho thì bỏ hiệu ứng đó, trận vẫn chạy đúng nhịp.

## Trần cho máy yếu (AN04 §4.3): 20 hệ hạt, 300 hạt.
const EMITTERS: int = 20
const BITS_EACH: int = 15
const SHEETS: int = 48
const BOLT_TAIL: int = 5
const BIT_PIXELS: int = 32

static var _shaders: Dictionary[String, Shader] = {}
static var _bit_meshes: Array[QuadMesh] = []

## Hướng nhìn cố định của camera, để các tấm đứng quay mặt về người xem.
var facing: Basis = Basis.IDENTITY
var _sheets: Array[MeshInstance3D] = []
var _emitters: Array[CPUParticles3D] = []
var _busy: Dictionary[Node, bool] = {}
var _random: RandomNumberGenerator = RandomNumberGenerator.new()


func _init() -> void:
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
	match FxLibrary.main().figures[figure]:
		"ground":
			at = Transform3D(_flat(Vector3.FORWARD) * Basis.from_scale(Vector3(size, size, 1)), foot + Vector3(0, _random.randf_range(0.04, 0.08), 0))
		"standing":
			# Tấm đứng quay về camera, mép dưới chạm đất, đủ gần camera để nằm trước cả đầu đơn vị.
			at = Transform3D(facing * Basis.from_scale(Vector3(size * 0.85, size, 1)), foot + facing.y * size * 0.94 + facing.z * (0.7 + (middle.y - foot.y) * 1.5))
		_:
			var tilt: Basis = facing * Basis(Vector3.BACK, _random.randf_range(-0.4, 0.4)) if figure != "shield" else facing
			at = Transform3D(tilt * Basis.from_scale(Vector3(size, size, 1)), _near(middle))
	_play(figure, at, kind, seconds, delay)


## Luồng quạt trên đất, từ [param from] tới quá [param to].
func fan(from: Vector3, to: Vector3, kind: FxLibrary.Style, seconds: float, delay: float) -> void:
	var way: Vector3 = Vector3(to.x - from.x, 0, to.z - from.z)
	var length: float = way.length() + 1.2
	way = way.normalized()
	_play("fan", Transform3D(_flat(way) * Basis.from_scale(Vector3(length / 2.0, length / 2.0, 1)), Vector3(from.x, 0.09, from.z) + way * length / 2.0), kind, seconds, delay)


func beam(from: Vector3, to: Vector3, kind: FxLibrary.Style, seconds: float, delay: float) -> void:
	var way: Vector3 = to - from
	if way.length() < 0.2:
		return
	var along: Vector3 = way.normalized()
	var up: Vector3 = facing.z.cross(along).normalized()
	_play("beam", Transform3D(Basis(along, up, along.cross(up)) * Basis.from_scale(Vector3(way.length() / 2.0, 0.45, 1)), _near((from + to) / 2.0)), kind, seconds, delay)


## Viên đạn bay cong kéo theo đuôi sáng, chạm đích đúng sau [param delay] + [param flight] giây.
func bolt(from: Vector3, to: Vector3, size: float, kind: FxLibrary.Style, delay: float, flight: float) -> void:
	for i: int in BOLT_TAIL:
		var scaled: float = size * (1.0 - i * 0.16)
		var orb: MeshInstance3D = _play("glow", Transform3D(facing * Basis.from_scale(Vector3(scaled, scaled, 1)), _near(from)), kind, flight, delay)
		if orb == null:
			return
		var fly: Tween = create_tween()
		fly.tween_interval(delay)
		fly.tween_method(func(t: float) -> void:
			var part: float = maxf(0.0, t - i * 0.06)
			part = part * part * (1.6 - 0.6 * part)
			orb.position = _near(from.lerp(to, part) + Vector3(0, sin(part * PI) * 0.7, 0)), 0.0, 1.0, flight)


# ── Hạt ─────────────────────────────────────────────────────────────────────

## Hạt văng ra mọi phía từ chỗ trúng.
func splash(at: Vector3, kind: FxLibrary.Style, strength: float, seconds: float) -> void:
	_spray(at, Vector3.UP, 85.0, 3.4 * strength, kind, seconds, 0.42 * strength, 0.2)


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


## Hạt phun theo luồng quạt.
func stream(from: Vector3, to: Vector3, kind: FxLibrary.Style, seconds: float) -> void:
	var way: Vector3 = to - from
	way.y = 0.0
	for i: int in 2:
		_spray(from, way.normalized(), 22.0, (way.length() + 1.2) / seconds * (1.0 - i * 0.4), kind, seconds, 0.4, 0.3)


## Mọi hạt tung ra một lần. Phun dần sẽ để lộ những hạt chưa tới lượt ở gốc.
func _spray(at: Vector3, way: Vector3, spread: float, speed: float, kind: FxLibrary.Style, seconds: float, size: float, radius: float) -> CPUParticles3D:
	var emitter: CPUParticles3D = _take(_emitters) as CPUParticles3D
	if emitter == null:
		return null
	emitter.mesh = _bit(kind.bit)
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
	emitter.scale_amount_min = size * 0.5
	emitter.scale_amount_max = size
	emitter.emission_shape = CPUParticles3D.EMISSION_SHAPE_SPHERE
	emitter.emission_sphere_radius = radius
	emitter.color = kind.color.lerp(kind.core, 0.35)
	emitter.position = at
	emitter.restart()
	var done: Tween = create_tween()
	done.tween_interval(seconds + 0.05)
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
	material.set_shader_parameter(&"rough", kind.rough)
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
	return at + facing.z * 1.1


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


static func _bit(id: FxLibrary.Bit) -> QuadMesh:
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
				FxLibrary.Bit.PLUS:
					depth = maxf(minf(0.24 - absf(p.x), 0.8 - absf(p.y)), minf(0.24 - absf(p.y), 0.8 - absf(p.x)))
				FxLibrary.Bit.ARROW:
					depth = 0.2 - absf(absf(p.x) * 0.9 - p.y - (0.5 if p.y < 0.0 else -0.1))
					depth = minf(depth, 0.75 - absf(p.x))
			image.set_pixel(x, y, Color(1, 1, 1, clampf(depth * 7.0, 0.0, 1.0)))
	return image
