class_name RarityGlow
extends Node3D
## Rồng hiếm nhìn khác ngay trên đảo và trong hồ sơ (EMOTIONAL_REWARD_V1 §5): viền sáng từ Sử thi, vệt sáng dưới chân từ Huyền thoại,
## đốm sáng quanh ngực ở Thần thoại. Chỉ để ngắm, không đổi chỉ số hay cỡ thân.

## Sáng hơn màu chữ của cùng bậc, vì đây là ánh sáng chứ không phải mực. Bậc không có ở đây thì không thêm gì.
const LIGHT: Dictionary[String, Color] = {"Epic": Color("a66bff"), "Legendary": Color("ffb52e"), "Mythic": Color("ff5c9e")}
const RIM: float = 0.9
const SPARKS: int = 6
## Từ con thứ bảy trở đi chỉ còn viền và vệt sáng, trừ máy mạnh.
const MOST_SPARKLING: int = 6
const SPARKLING: StringName = &"sparkling_dragons"

static var _halo: Mesh

var _rarity: String
var _element: String
var _model: DragonModel


## Thêm ánh sáng vào [param model]; bậc thường thì để nguyên.
static func dress(model: DragonModel, dragon: DragonState) -> void:
	# Mặt nạ do họa sĩ khoanh sẵn. Loài Common cũng có thể sinh cá thể hiếm.
	var body: MeshInstance3D = model.find_child("Body", true, false)
	var skin: ShaderMaterial = body.material_override as ShaderMaterial
	var painted := skin != null and skin.shader == preload("res://assets/shaders/dragon_hand_painted.gdshader")
	var rim := LIGHT.has(dragon.rarity)
	if painted or (skin != null and skin.shader == GeneLook.HAND_PAINTED):
		var mask := skin.get_shader_parameter(&"emission_tex") as Texture2D
		var accent := mask != null and (rim or dragon.rarity in ["Uncommon", "Rare"])
		# Da gen đã là bản riêng. Giữ đúng vật liệu mà hoạt cảnh điều khiển.
		if painted and (accent or rim):
			skin = skin.duplicate()
			body.material_override = skin
		if accent:
			skin.set_shader_parameter(&"emission_strength", 0.35)
	if not rim:
		return
	var glow: RarityGlow = RarityGlow.new()
	glow._rarity = dragon.rarity
	glow._element = dragon.element
	glow._model = model
	if skin == null:
		skin = GeneLook.skin_of(body)
	body.material_override = skin
	skin.set_shader_parameter(&"rarity_light", LIGHT[dragon.rarity])
	skin.set_shader_parameter(&"rarity_rim", RIM)
	model.add_child(glow)


## Những phần thêm lên ngoài viền sáng, theo sức máy.
static func extras(rarity: String, quality: String, still: bool) -> Array[String]:
	var out: Array[String] = []
	if quality == PaceKeeper.LOW or rarity == "Epic" or not LIGHT.has(rarity):
		return out
	out.append("halo")
	if rarity == "Mythic" and not still:
		out.append("sparks")
	return out


func _ready() -> void:
	Settings.changed.connect(_rebuild)
	_rebuild()


func _rebuild() -> void:
	remove_from_group(SPARKLING)
	for child: Node in get_children():
		child.queue_free()
	var quality: String = PaceKeeper.level(Settings.quality, PaceKeeper.memory())
	var parts: Array[String] = extras(_rarity, quality, Settings.reduced_motion or _model.still)
	if parts.has("halo"):
		add_child(_make_halo())
	if parts.has("sparks") and (quality == PaceKeeper.HIGH or get_tree().get_nodes_in_group(SPARKLING).size() < MOST_SPARKLING):
		add_to_group(SPARKLING)
		add_child(_make_sparks())


func _make_halo() -> MeshInstance3D:
	if _halo == null:
		var plane: PlaneMesh = PlaneMesh.new()
		plane.size = Vector2.ONE * 2.0
		_halo = plane
	var node: MeshInstance3D = MeshInstance3D.new()
	node.mesh = _halo
	node.material_override = _light_material("halo" + _rarity, Color(LIGHT[_rarity], 0.7), false)
	node.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	node.position.y = 0.04
	node.scale = Vector3.ONE * _model.reach * 1.25
	return node


func _make_sparks() -> CPUParticles3D:
	var dot: QuadMesh = QuadMesh.new()
	dot.size = Vector2.ONE * 0.09 * _model.height
	dot.material = _light_material("spark" + _element, Palette.ELEMENTS.get(_element, LIGHT[_rarity]).lightened(0.35), true)
	var node: CPUParticles3D = CPUParticles3D.new()
	node.mesh = dot
	node.amount = SPARKS
	node.lifetime = 2.4
	node.preprocess = 2.4
	node.emission_shape = CPUParticles3D.EMISSION_SHAPE_SPHERE_SURFACE
	node.emission_sphere_radius = _model.reach * 0.75
	node.position.y = _model.height * 0.5
	node.direction = Vector3.UP
	node.spread = 25.0
	node.gravity = Vector3.ZERO
	node.initial_velocity_min = 0.12
	node.initial_velocity_max = 0.3
	var swell: Curve = Curve.new()
	swell.add_point(Vector2(0, 0))
	swell.add_point(Vector2(0.4, 1))
	swell.add_point(Vector2(1, 0))
	node.scale_amount_curve = swell
	return node


static var _materials: Dictionary[String, StandardMaterial3D] = {}


## Chấm sáng tròn mờ dần ra mép.
static func _light_material(key: String, color: Color, facing: bool) -> StandardMaterial3D:
	if _materials.has(key):
		return _materials[key]
	var ramp: Gradient = Gradient.new()
	ramp.set_color(0, Color.WHITE)
	ramp.set_color(1, Color(1, 1, 1, 0))
	var round_light: GradientTexture2D = GradientTexture2D.new()
	round_light.gradient = ramp
	round_light.fill = GradientTexture2D.FILL_RADIAL
	round_light.fill_from = Vector2(0.5, 0.5)
	round_light.fill_to = Vector2(1.0, 0.5)
	round_light.width = 64
	round_light.height = 64
	var made: StandardMaterial3D = StandardMaterial3D.new()
	made.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	made.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
	made.albedo_color = color
	made.albedo_texture = round_light
	if facing:
		made.billboard_mode = BaseMaterial3D.BILLBOARD_PARTICLES
	_materials[key] = made
	return made
