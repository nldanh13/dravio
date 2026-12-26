class_name PrankFx
extends CPUParticles3D
## Hạt của một trò chọc phá: khói, bụi, lá, tia điện. Tung ra rồi tự dọn. Luồng phun nằm ở [PrankStream].

enum Kind { FIRE, SMOKE, STEAM, WATER, ICE, SPARK, WIND, DUST, LEAF, GLOW, SHADE, HEART }

## Vẻ của một loại hạt. Cục hơi (PUFF) mòn dần rồi hết; các hạt khác nhỏ dần.
class Look extends RefCounted:
	var bit: FxLibrary.Bit
	var from: Color
	var to: Color
	var pull: float
	var size: float

	func _init(p_bit: FxLibrary.Bit, p_from: Color, p_to: Color, p_pull: float, p_size: float) -> void:
		bit = p_bit
		from = p_from
		to = Color(p_to, 0.0)
		pull = p_pull
		size = p_size

static var LOOKS: Dictionary[Kind, Look] = {
	Kind.FIRE: Look.new(FxLibrary.Bit.DROP, Color("ffd25e"), Color("f0531f"), 1.6, 0.24),
	Kind.SMOKE: Look.new(FxLibrary.Bit.PUFF, Color("7b6a66"), Color("a89a94"), 1.3, 0.42),
	Kind.STEAM: Look.new(FxLibrary.Bit.PUFF, Color("f7fbfb"), Color("ffffff"), 1.5, 0.5),
	Kind.WATER: Look.new(FxLibrary.Bit.DOT, Color("bfe6ee"), Color("8fd0e2"), -5.0, 0.18),
	Kind.ICE: Look.new(FxLibrary.Bit.SHARD, Color("e4f7ff"), Color("9ed8f0"), -6.0, 0.32),
	Kind.SPARK: Look.new(FxLibrary.Bit.SHARD, Color("fff59a"), Color("ffcc33"), 0.0, 0.3),
	Kind.WIND: Look.new(FxLibrary.Bit.PUFF, Color("e4f7ea"), Color("c8ecd8"), 0.2, 0.42),
	Kind.DUST: Look.new(FxLibrary.Bit.PUFF, Color("c9a878"), Color("d9bf97"), 0.4, 0.46),
	Kind.LEAF: Look.new(FxLibrary.Bit.LEAF, Color("7cc457"), Color("e8b64c"), -1.6, 0.34),
	Kind.GLOW: Look.new(FxLibrary.Bit.DOT, Color("fff0a8"), Color("ffd973"), 0.3, 0.16),
	Kind.SHADE: Look.new(FxLibrary.Bit.PUFF, Color("5b4488"), Color("3f2f66"), 0.7, 0.44),
	Kind.HEART: Look.new(FxLibrary.Bit.DOT, Color("f54d6b"), Color("ff738c"), 0.8, 0.34),
}

static var _love: QuadMesh


func _init(kind: Kind, many: int, seconds: float, size: float) -> void:
	var look: Look = LOOKS[kind]
	var puffy: bool = look.bit == FxLibrary.Bit.PUFF
	mesh = _heart() if kind == Kind.HEART else FxPool.bit_mesh(look.bit)
	amount = many
	lifetime = seconds
	one_shot = true
	emitting = false
	local_coords = false
	gravity = Vector3(0, look.pull, 0)
	cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	if kind != Kind.HEART:
		angle_min = -180.0
		angle_max = 180.0
	var ramp: Gradient = Gradient.new()
	ramp.offsets = PackedFloat32Array([0.0, 0.5, 1.0])
	ramp.colors = PackedColorArray([look.from, look.from.lerp(Color(look.to, 1.0), 0.6), look.to])
	color_ramp = ramp
	# Vài hạt to, nhiều hạt nhỏ, để không đều như chấm bi.
	scale_amount_min = look.size * size * 0.4
	scale_amount_max = look.size * size
	var grow: Curve = Curve.new()
	grow.max_value = 1.25
	grow.add_point(Vector2(0, 0.45 if puffy else 1.0))
	grow.add_point(Vector2(0.4, 1.0))
	grow.add_point(Vector2(1, 1.15 if puffy else 0.2))
	scale_amount_curve = grow


static func _heart() -> QuadMesh:
	if _love == null:
		_love = FxPool.bit_mesh(FxLibrary.Bit.DOT).duplicate() as QuadMesh
		var paint: StandardMaterial3D = _love.material.duplicate()
		var side: int = 48
		var picture: Image = Image.create_empty(side, side, false, Image.FORMAT_RGBA8)
		for y: int in side:
			for x: int in side:
				var at: Vector2 = Vector2((x + 0.5) / side - 0.5, 0.54 - (y + 0.5) / side) * 2.7
				var inside: float = pow(at.length_squared() - 1.0, 3) - at.x * at.x * pow(at.y, 3)
				picture.set_pixel(x, y, Color(1, 1, 1, clampf(0.5 - inside * 4.0, 0.0, 1.0)))
		paint.albedo_texture = ImageTexture.create_from_image(picture)
		_love.material = paint
	return _love


## Hạt lẻ bay dọc luồng phun từ [param from] tới [param to] trong [param seconds] giây.
static func ride(parent: Node, kind: Kind, from: Vector3, to: Vector3, seconds: float) -> PrankFx:
	var way: Vector3 = to - from
	var life: float = 0.45
	var fx: PrankFx = PrankFx.new(kind, 8, life, 0.9)
	parent.add_child(fx)
	fx.position = from
	fx.direction = way.normalized()
	fx.spread = 16.0
	fx.initial_velocity_max = way.length() / life
	fx.initial_velocity_min = fx.initial_velocity_max * 0.6
	fx.gravity *= 0.3
	fx.one_shot = false
	fx.emitting = true
	var stop: Tween = fx.create_tween()
	stop.tween_interval(seconds)
	stop.tween_callback(fx.set_emitting.bind(false))
	stop.tween_interval(life + 0.1)
	stop.tween_callback(fx.queue_free)
	return fx


## Bung một cụm quanh [param at].
static func burst(parent: Node, kind: Kind, at: Vector3, radius: float, many: int = 16, force: float = 1.6) -> PrankFx:
	var fx: PrankFx = PrankFx.new(kind, many, 0.9, clampf(radius * 1.3, 0.6, 1.4))
	parent.add_child(fx)
	# Nhích về phía máy quay để thân rồng to không nuốt mất cụm hạt.
	var camera: Camera3D = fx.get_viewport().get_camera_3d()
	fx.position = at + (camera.global_basis.z * radius * 1.6 if camera != null else Vector3.ZERO)
	fx.explosiveness = 0.9
	fx.direction = Vector3.UP
	fx.spread = 100.0
	fx.emission_shape = EMISSION_SHAPE_SPHERE
	fx.emission_sphere_radius = radius
	fx.initial_velocity_min = force * 0.4
	fx.initial_velocity_max = force
	fx.emitting = true
	var gone: Tween = fx.create_tween()
	gone.tween_interval(1.2)
	gone.tween_callback(fx.queue_free)
	return fx
