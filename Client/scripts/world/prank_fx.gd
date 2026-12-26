class_name PrankFx
extends CPUParticles3D
## Hạt của một trò chọc phá: luồng phun, khói, lá, tia điện. Tung ra rồi tự dọn.

enum Kind { FIRE, SMOKE, STEAM, WATER, ICE, SPARK, WIND, DUST, LEAF, GLOW, SHADE, HEART }

## Màu đầu, màu cuối, trọng lực, cỡ hạt, có phải đám mềm không.
const LOOKS: Dictionary[Kind, Array] = {
	Kind.FIRE: [Color(1.0, 0.8, 0.35, 0.95), Color(0.95, 0.25, 0.05, 0.0), 1.6, 0.5, true],
	Kind.SMOKE: [Color(0.36, 0.33, 0.32, 0.5), Color(0.5, 0.48, 0.47, 0.0), 1.3, 0.5, true],
	Kind.STEAM: [Color(1.0, 1.0, 1.0, 0.6), Color(1.0, 1.0, 1.0, 0.0), 1.5, 0.6, true],
	Kind.WATER: [Color("bfe6ee"), Color("8fd0e2"), -5.0, 0.16, false],
	Kind.ICE: [Color("e4f7ff"), Color("9ed8f0"), -6.0, 0.18, false],
	Kind.SPARK: [Color(1.0, 0.97, 0.6, 1.0), Color(1.0, 0.8, 0.2, 0.0), 0.0, 0.36, true],
	Kind.WIND: [Color(0.93, 1.0, 0.95, 0.5), Color(0.8, 0.95, 0.88, 0.0), 0.2, 0.6, true],
	Kind.DUST: [Color(0.72, 0.58, 0.42, 0.7), Color(0.78, 0.66, 0.5, 0.0), 0.4, 0.6, true],
	Kind.LEAF: [Color("7cc457"), Color("e8b64c"), -1.6, 0.17, false],
	Kind.GLOW: [Color(1.0, 0.95, 0.7, 0.9), Color(1.0, 0.85, 0.45, 0.0), 0.3, 0.45, true],
	Kind.SHADE: [Color(0.27, 0.2, 0.42, 0.75), Color(0.2, 0.15, 0.32, 0.0), 0.7, 0.6, true],
	Kind.HEART: [Color(0.96, 0.3, 0.42, 1.0), Color(1.0, 0.45, 0.55, 0.0), 0.8, 0.34, true],
}

static var _soft: QuadMesh
static var _bit: SphereMesh
static var _love: QuadMesh


func _init(kind: Kind, many: int, seconds: float, size: float) -> void:
	var look: Array = LOOKS[kind]
	var soft: bool = look[4]
	mesh = _heart() if kind == Kind.HEART else _puff() if soft else _drop()
	amount = many
	lifetime = seconds
	one_shot = true
	emitting = false
	local_coords = false
	gravity = Vector3(0, look[2], 0)
	cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	var ramp: Gradient = Gradient.new()
	ramp.set_color(0, look[0])
	ramp.set_color(1, look[1])
	color_ramp = ramp
	scale_amount_min = (look[3] as float) * size * 0.6
	scale_amount_max = (look[3] as float) * size
	var grow: Curve = Curve.new()
	grow.add_point(Vector2(0, 0.45 if soft else 1.0))
	grow.add_point(Vector2(0.5, 1.0))
	grow.add_point(Vector2(1, 1.25 if soft else 0.0))
	grow.max_value = 1.25
	scale_amount_curve = grow


static func _puff() -> QuadMesh:
	if _soft == null:
		_soft = QuadMesh.new()
		var spot: GradientTexture2D = GradientTexture2D.new()
		spot.fill = GradientTexture2D.FILL_RADIAL
		spot.fill_from = Vector2(0.5, 0.5)
		spot.fill_to = Vector2(1.0, 0.5)
		spot.gradient = Gradient.new()
		spot.gradient.set_color(0, Color.WHITE)
		spot.gradient.set_color(1, Color(1, 1, 1, 0))
		var paint: StandardMaterial3D = StandardMaterial3D.new()
		paint.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
		paint.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
		paint.vertex_color_use_as_albedo = true
		paint.billboard_mode = BaseMaterial3D.BILLBOARD_PARTICLES
		paint.billboard_keep_scale = true
		paint.albedo_texture = spot
		_soft.material = paint
	return _soft


static func _heart() -> QuadMesh:
	if _love == null:
		_love = _puff().duplicate() as QuadMesh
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


static func _drop() -> SphereMesh:
	if _bit == null:
		_bit = SphereMesh.new()
		_bit.radius = 0.5
		_bit.height = 1.0
		_bit.radial_segments = 6
		_bit.rings = 3
		var paint: StandardMaterial3D = StandardMaterial3D.new()
		paint.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
		paint.vertex_color_use_as_albedo = true
		_bit.material = paint
	return _bit


## Luồng phun từ [param from] tới vừa quá [param to], kéo dài [param seconds].
static func stream(parent: Node, kind: Kind, from: Vector3, to: Vector3, seconds: float) -> PrankFx:
	var way: Vector3 = to - from
	var life: float = 0.45
	var fx: PrankFx = PrankFx.new(kind, 26, life, 0.8)
	parent.add_child(fx)
	fx.position = from
	fx.direction = way.normalized()
	fx.spread = 9.0
	fx.initial_velocity_max = (way.length() + 0.3) / life
	fx.initial_velocity_min = fx.initial_velocity_max * 0.8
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
	fx.position = at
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
