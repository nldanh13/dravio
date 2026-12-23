class_name BattleEffects
extends Node3D
## Hiệu ứng trên sân: mẫu hình × màu nguyên tố (AN04 §4.1), không làm riêng cho từng kỹ năng.
## Mọi tấm hình và hệ hạt lấy từ kho có sẵn. Hết kho thì bỏ hiệu ứng đó, trận vẫn chạy đúng nhịp.

enum Sheet { RING, FAN, CLAW, BEAM, STAR, WARNING, SHIELD, GLOW }
enum Bit { DOT, SHARD, DROP, LEAF, PLUS, ARROW }

const SHADER: Shader = preload("res://shaders/battle_fx.gdshader")
## Trần cho máy yếu (AN04 §4.3): 20 hệ hạt, 300 hạt.
const EMITTERS: int = 20
const BITS_EACH: int = 15
const SHEETS: int = 40
const BOLT_TAIL: int = 4
const BIT_PIXELS: int = 32
const WARNING_COLOR: Color = Color("ff5a36")

## Cách một nguyên tố hiện ra: màu, lõi sáng, dạng hạt, lực kéo theo trục đứng và độ gai của viền.
class Style extends RefCounted:
	var color: Color
	var core: Color
	var bit: Bit
	var pull: float
	var rough: float

	func _init(p_color: Color, p_core: Color, p_bit: Bit, p_pull: float, p_rough: float) -> void:
		color = p_color
		core = p_core
		bit = p_bit
		pull = p_pull
		rough = p_rough

static var _styles: Dictionary[String, Style] = {}
static var _bit_meshes: Array[QuadMesh] = []

## Hướng nhìn cố định của camera, để các tấm đứng quay mặt về người xem.
var facing: Basis = Basis.IDENTITY
var _sheets: Array[MeshInstance3D] = []
var _emitters: Array[CPUParticles3D] = []
var _busy: Dictionary[Node, bool] = {}
var _random: RandomNumberGenerator = RandomNumberGenerator.new()


## Kiểu của một nguyên tố, hoặc của hiệu ứng hỗ trợ: heal, shield, power, guard.
static func style(id: String) -> Style:
	if _styles.is_empty():
		_styles = {
			"fire": Style.new(Color("f0531f"), Color("ffe27a"), Bit.DROP, 3.0, 0.45),
			"wood": Style.new(Color("4fa53c"), Color("dcf59a"), Bit.LEAF, -2.0, 0.2),
			"earth": Style.new(Color("96602c"), Color("f0cf95"), Bit.SHARD, -9.0, 0.7),
			"lightning": Style.new(Color("7b45f2"), Color("fdf6ff"), Bit.SHARD, 0.0, 1.0),
			"water": Style.new(Color("1f7ae0"), Color("c9f1ff"), Bit.DOT, -7.0, 0.0),
			"ice": Style.new(Color("55b9e8"), Color("ffffff"), Bit.SHARD, -3.0, 0.9),
			"wind": Style.new(Color("3fb98a"), Color("e6fff2"), Bit.LEAF, 1.0, 0.0),
			"light": Style.new(Color("f5a81c"), Color("fffbe0"), Bit.DOT, 1.5, 0.3),
			"dark": Style.new(Color("55389c"), Color("d9b8ff"), Bit.DOT, 1.5, 0.5),
			"heal": Style.new(Color("35a84a"), Color("d8ffc4"), Bit.PLUS, 1.5, 0.0),
			"shield": Style.new(Color("2f9fe0"), Color("e2f8ff"), Bit.DOT, 0.5, 0.0),
			"power": Style.new(Color("ef6a1a"), Color("ffe9a8"), Bit.ARROW, 1.5, 0.3),
			"guard": Style.new(Color("c98a1e"), Color("fff0bd"), Bit.ARROW, 1.0, 0.0),
		}
	return _styles.get(id, _styles["light"])


func _init() -> void:
	var quad: QuadMesh = QuadMesh.new()
	quad.size = Vector2.ONE * 2.0
	for i: int in SHEETS:
		var sheet: MeshInstance3D = MeshInstance3D.new()
		sheet.mesh = quad
		sheet.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
		var material: ShaderMaterial = ShaderMaterial.new()
		material.shader = SHADER
		sheet.material_override = material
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


# ── Hình ────────────────────────────────────────────────────────────────────

## Vòng lan từ [param at] tới bán kính [param radius].
func ring(at: Vector3, radius: float, kind: Style, seconds: float) -> void:
	_play(Sheet.RING, Transform3D(_flat(Vector3.FORWARD) * Basis.from_scale(Vector3(radius, radius, 1)), at + Vector3(0, 0.05, 0)), kind, seconds)


func warning(at: Vector3, radius: float, seconds: float) -> void:
	_play(Sheet.WARNING, Transform3D(_flat(Vector3.FORWARD) * Basis.from_scale(Vector3(radius, radius, 1)), at + Vector3(0, 0.07, 0)),
		Style.new(WARNING_COLOR, Color.WHITE, Bit.DOT, 0.0, 0.0), seconds)


## Luồng quạt từ miệng [param from], dài tới hết [param to], kèm hạt phun cùng hướng.
func cone(from: Vector3, to: Vector3, kind: Style, seconds: float) -> void:
	var way: Vector3 = Vector3(to.x - from.x, 0, to.z - from.z)
	var length: float = way.length() + 1.2
	way = way.normalized()
	var middle: Vector3 = Vector3(from.x, 0.09, from.z) + way * length / 2.0
	_play(Sheet.FAN, Transform3D(_flat(way) * Basis.from_scale(Vector3(length / 2.0, length / 2.0, 1)), middle), kind, seconds)
	for i: int in 2:
		spray(from, way, 22.0, length / seconds * (1.0 - i * 0.45), kind, seconds, 0.5, 0.25)


func claw(at: Vector3, size: float, kind: Style, seconds: float) -> void:
	var turn: Basis = facing * Basis(Vector3.BACK, _random.randf_range(-0.5, 0.5))
	_play(Sheet.CLAW, Transform3D(turn * Basis.from_scale(Vector3(size, size, 1)), _near(at)), kind, seconds)


func star(at: Vector3, size: float, kind: Style, seconds: float) -> void:
	_play(Sheet.STAR, Transform3D(facing * Basis.from_scale(Vector3(size, size, 1)), _near(at)), kind, seconds)


func shield(at: Vector3, size: float, seconds: float) -> void:
	_play(Sheet.SHIELD, Transform3D(facing * Basis.from_scale(Vector3(size, size, 1)), _near(at)), style("shield"), seconds)


## Quầng sáng tụ dưới chân trước khi ra chiêu.
func glow(at: Vector3, radius: float, kind: Style, seconds: float) -> void:
	_play(Sheet.GLOW, Transform3D(_flat(Vector3.FORWARD) * Basis.from_scale(Vector3(radius, radius, 1)), at + Vector3(0, 0.06, 0)), kind, seconds)


func beam(from: Vector3, to: Vector3, kind: Style, seconds: float) -> void:
	var way: Vector3 = to - from
	if way.length() < 0.2:
		return
	var along: Vector3 = way.normalized()
	var up: Vector3 = facing.z.cross(along).normalized()
	var turn: Basis = Basis(along, up, along.cross(up))
	_play(Sheet.BEAM, Transform3D(turn * Basis.from_scale(Vector3(way.length() / 2.0, 0.34, 1)), _near((from + to) / 2.0)), kind, seconds)


## Viên đạn bay cong kéo theo đuôi sáng, chạm đích đúng sau [param delay] + [param flight] giây.
func bolt(from: Vector3, to: Vector3, kind: Style, delay: float, flight: float) -> void:
	for i: int in BOLT_TAIL:
		var size: float = 0.5 * (1.0 - i * 0.2)
		var orb: MeshInstance3D = _play(Sheet.GLOW, Transform3D(facing * Basis.from_scale(Vector3(size, size, 1)), from), kind, flight, delay)
		if orb == null:
			return
		var fly: Tween = create_tween()
		fly.tween_interval(delay)
		fly.tween_method(func(t: float) -> void:
			var at: float = maxf(0.0, t - i * 0.07)
			orb.position = _near(from.lerp(to, at) + Vector3(0, sin(at * PI) * 0.6, 0)), 0.0, 1.0, flight)


# ── Hạt ─────────────────────────────────────────────────────────────────────

## Hạt văng ra mọi phía từ chỗ trúng.
func splash(at: Vector3, kind: Style, strength: float, seconds: float) -> void:
	spray(at, Vector3.UP, 85.0, 3.2 * strength, kind, seconds, 0.42 * strength, 0.2)


## Hạt bay lên quanh người, dùng cho hồi máu và tăng sức.
func rise(at: Vector3, kind: Style, seconds: float) -> void:
	spray(at, Vector3.UP, 8.0, 1.5, kind, seconds, 0.42, 0.75)


## Hạt tung sát đất theo vòng, dùng cho cú nện và lúc gục.
func dust(at: Vector3, radius: float, kind: Style, seconds: float) -> void:
	spray(at + Vector3(0, 0.15, 0), Vector3.UP, 60.0, 2.6, kind, seconds, 0.45, radius)


## Mọi hạt tung ra một lần. Phun dần sẽ để lộ những hạt chưa tới lượt ở gốc.
func spray(at: Vector3, way: Vector3, spread: float, speed: float, kind: Style, seconds: float, size: float, radius: float) -> void:
	var emitter: CPUParticles3D = _take(_emitters) as CPUParticles3D
	if emitter == null:
		return
	_dress(emitter, kind, way, spread, speed, seconds, size, radius)
	emitter.position = at
	emitter.restart()
	var done: Tween = create_tween()
	done.tween_interval(seconds + 0.05)
	done.tween_callback(_give.bind(emitter))


func _dress(emitter: CPUParticles3D, kind: Style, way: Vector3, spread: float, speed: float, seconds: float, size: float, radius: float) -> void:
	emitter.mesh = _bit(kind.bit)
	emitter.lifetime = maxf(seconds, 0.05)
	emitter.direction = way
	emitter.spread = spread
	emitter.initial_velocity_min = speed * 0.4
	emitter.initial_velocity_max = speed
	emitter.gravity = Vector3(0, kind.pull, 0)
	# Dấu cộng và mũi tên phải đứng thẳng để đọc được.
	var turn: float = 0.0 if kind.bit >= Bit.PLUS else 180.0
	emitter.angle_min = -turn
	emitter.angle_max = turn
	emitter.scale_amount_min = size * 0.6
	emitter.scale_amount_max = size
	emitter.emission_shape = CPUParticles3D.EMISSION_SHAPE_SPHERE
	emitter.emission_sphere_radius = radius
	emitter.color = kind.color.lerp(kind.core, 0.35)


# ── Kho ─────────────────────────────────────────────────────────────────────

func _play(shape: Sheet, at: Transform3D, kind: Style, seconds: float, delay: float = 0.0) -> MeshInstance3D:
	var sheet: MeshInstance3D = _take(_sheets) as MeshInstance3D
	if sheet == null:
		return null
	sheet.transform = at
	var material: ShaderMaterial = sheet.material_override
	material.set_shader_parameter(&"shape", shape)
	material.set_shader_parameter(&"color", kind.color)
	material.set_shader_parameter(&"core", kind.core)
	material.set_shader_parameter(&"rough", kind.rough)
	material.set_shader_parameter(&"seed", _random.randf())
	material.set_shader_parameter(&"t", 0.0)
	var run: Tween = create_tween()
	if delay > 0.0:
		run.tween_interval(delay)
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
	out.offsets = PackedFloat32Array([0.0, 0.6, 1.0])
	out.colors = PackedColorArray([Color.WHITE, Color.WHITE, Color(1, 1, 1, 0)])
	return out


static func _shrink() -> Curve:
	var out: Curve = Curve.new()
	out.add_point(Vector2(0, 0.7))
	out.add_point(Vector2(0.2, 1))
	out.add_point(Vector2(1, 0.35))
	return out


static func _bit(id: Bit) -> QuadMesh:
	if _bit_meshes.is_empty():
		for i: int in Bit.size():
			var material: StandardMaterial3D = StandardMaterial3D.new()
			material.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
			material.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
			material.billboard_mode = BaseMaterial3D.BILLBOARD_PARTICLES
			material.billboard_keep_scale = true
			material.vertex_color_use_as_albedo = true
			material.albedo_texture = ImageTexture.create_from_image(_draw_bit(i as Bit))
			var mesh: QuadMesh = QuadMesh.new()
			mesh.material = material
			_bit_meshes.append(mesh)
	return _bit_meshes[id]


## Vẽ dạng hạt trắng, viền mềm; màu do hệ hạt nhuộm.
static func _draw_bit(id: Bit) -> Image:
	var image: Image = Image.create_empty(BIT_PIXELS, BIT_PIXELS, false, Image.FORMAT_RGBA8)
	for y: int in BIT_PIXELS:
		for x: int in BIT_PIXELS:
			var p: Vector2 = (Vector2(x, y) + Vector2.ONE * 0.5) / BIT_PIXELS * 2.0 - Vector2.ONE
			# Số dương là nằm trong hình.
			var depth: float = 0.0
			match id:
				Bit.DOT:
					depth = 0.85 - p.length()
				Bit.SHARD:
					depth = 0.85 - absf(p.y) - absf(p.x) * 2.2
				Bit.DROP:
					depth = 0.6 - Vector2(p.x * lerpf(2.4, 1.0, (p.y + 1.0) / 2.0), p.y - 0.25 if p.y > 0.25 else (p.y - 0.25) * 0.5).length()
				Bit.LEAF:
					depth = 1.05 - Vector2(absf(p.x) + 0.62, p.y * 0.95).length()
				Bit.PLUS:
					depth = maxf(minf(0.24 - absf(p.x), 0.8 - absf(p.y)), minf(0.24 - absf(p.y), 0.8 - absf(p.x)))
				Bit.ARROW:
					depth = 0.2 - absf(absf(p.x) * 0.9 - p.y - (0.5 if p.y < 0.0 else -0.1))
					depth = minf(depth, 0.75 - absf(p.x))
			image.set_pixel(x, y, Color(1, 1, 1, clampf(depth * 7.0, 0.0, 1.0)))
	return image
