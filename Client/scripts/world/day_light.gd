class_name DayLight
extends Node3D
## Ngày đêm trên đảo: đổi màu nắng, trời và biển theo [SkyRules], ban đêm thắp đèn quanh công trình và các cây đèn.
## Chỉ để nhìn. Nền, chữ và dấu báo trên đảo không phụ thuộc ánh sáng này.

## Trời vừa sang buổi khác khi người chơi đang ở đảo.
signal turned(phase: SkyRules.Phase)

const STEP: float = 2.0
const WARM: Color = Color(1.0, 0.72, 0.36)
const STRENGTH: float = 0.5
## Vệt sáng quanh chân công trình rộng gấp mấy lần nền của nó, và quanh một cây đèn, tính bằng ô.
const SPREAD: float = 2.1
const LAMP_SIZE: float = 3.4
const FLIES: int = 48
const FLY_SIZE: float = 0.42

## Giờ cố định cho các bài chụp ảnh; âm là theo giờ máy chủ.
static var fixed: int = -1

var _sun: DirectionalLight3D
var _air: Environment
var _sea: ShaderMaterial
var _day_sun: Color
var _day_air: Color
var _day_back: Color
## Màu ban ngày của từng tham số màu trong shader biển.
var _day_sea: Dictionary[StringName, Color] = {}
var _pools: MultiMeshInstance3D
var _glow: StandardMaterial3D
var _flies: MultiMeshInstance3D
var _fly_paint: ShaderMaterial
var _places: Array[Vector3] = []
## Buổi ở lần xem trước; -1 khi vừa mở đảo hoặc trời đang được giữ sáng.
var _phase: int = -1


func _init(sun: DirectionalLight3D, air: Environment, sea: ShaderMaterial) -> void:
	_sun = sun
	_air = air
	_sea = sea
	_day_sun = sun.light_color
	_day_air = air.ambient_light_color
	_day_back = air.background_color
	for entry: Dictionary in sea.shader.get_shader_uniform_list():
		if entry["type"] == TYPE_COLOR:
			var id: StringName = entry["name"]
			var day: Variant = sea.get_shader_parameter(id)
			if day == null:
				day = RenderingServer.shader_get_parameter_default(sea.shader.get_rid(), id)
			# Chạy không màn hình thì không có giá trị mặc định, mà cũng không có gì để vẽ.
			if day != null:
				_day_sea[id] = _color(day)


static func _color(value: Variant) -> Color:
	if value is Color:
		return value
	var parts: Vector3 = value
	return Color(parts.x, parts.y, parts.z)


func _ready() -> void:
	_glow = StandardMaterial3D.new()
	_glow.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	_glow.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
	_glow.blend_mode = BaseMaterial3D.BLEND_MODE_ADD
	_glow.albedo_texture = _soft_disc()
	var quad: PlaneMesh = PlaneMesh.new()
	quad.size = Vector2.ONE
	_pools = MultiMeshInstance3D.new()
	_pools.multimesh = MultiMesh.new()
	_pools.multimesh.transform_format = MultiMesh.TRANSFORM_3D
	_pools.multimesh.mesh = quad
	_pools.material_override = _glow
	_pools.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	add_child(_pools)
	_flies = _make_flies()
	add_child(_flies)
	Settings.changed.connect(refresh)
	var timer: Timer = Timer.new()
	timer.wait_time = STEP
	timer.timeout.connect(refresh)
	add_child(timer)
	timer.start()
	Router.changed.connect(refresh)
	refresh()


## Đèn ở quanh công trình đã xây xong và ở từng cây đèn trang trí.
func light(state: IslandState) -> void:
	var places: Array[Vector3] = []
	for building: BuildingState in state.buildings:
		if building.level > 0:
			var def: Catalog.Building = Catalog.p1().building(building.type_id)
			var size: float = float(def.footprint if def != null else 3)
			places.append(Vector3(building.x + size / 2, size * SPREAD, building.y + size / 2))
	for item: Decoration in state.decor.values():
		if DecorModel.is_lantern(item.type_id):
			places.append(Vector3(item.cell.x + 0.5, LAMP_SIZE, item.cell.y + 0.5))
	if places == _places:
		return
	_places = places
	_pools.multimesh.instance_count = places.size()
	for i: int in places.size():
		# Lệch nhau một chút để hai vệt gần nhau không nhấp nháy.
		var spot: Vector3 = Vector3(places[i].x, 0.045 + 0.0015 * (i % 8), -places[i].z)
		_pools.multimesh.set_instance_transform(i, Transform3D(Basis.from_scale(Vector3(places[i].y, 1, places[i].y)), spot))


func refresh() -> void:
	# Rời đảo lúc còn mở màn con thì màn đó đóng sau khi trời và camera đã ra khỏi cây.
	if not is_inside_tree():
		return
	var state: IslandState = Session.state
	# Người mới học chơi dưới trời sáng. Sân đấu dùng chung mặt trời này nên trận nào cũng ở ban ngày.
	var bright: bool = state == null or not state.account.tutorial_done or Router.is_open("battle")
	var now: int = 0 if bright else fixed if fixed >= 0 else Session.server_now()
	var look: SkyRules.Look = SkyRules.look(now)
	_sun.light_color = _day_sun * look.sun
	_air.ambient_light_color = _day_air * look.ambient
	_air.background_color = _day_back * look.sea
	for id: StringName in _day_sea:
		_sea.set_shader_parameter(id, _day_sea[id] * look.sea)
	_pools.visible = look.lamps > 0.0
	_glow.albedo_color = Color(WARM, look.lamps * STRENGTH)
	_flies.visible = _pools.visible
	_fly_paint.set_shader_parameter("strength", look.lamps)
	_fly_paint.set_shader_parameter("motion", 0.0 if Settings.reduced_motion else 1.0)
	AudioManager.set_night(not bright and MoodRules.is_night(now))
	var phase: int = -1 if bright else SkyRules.phase(now)
	var before: int = _phase
	_phase = phase
	if before >= 0 and phase >= 0 and before != phase:
		turned.emit(phase as SkyRules.Phase)


## Đom đóm rải quanh vùng đã mở, vẽ một lượt.
func _make_flies() -> MultiMeshInstance3D:
	var random: RandomNumberGenerator = RandomNumberGenerator.new()
	random.seed = 20261225
	_fly_paint = ShaderMaterial.new()
	_fly_paint.shader = preload("res://shaders/firefly.gdshader")
	var quad: QuadMesh = QuadMesh.new()
	quad.size = Vector2.ONE * FLY_SIZE
	var many: MultiMesh = MultiMesh.new()
	many.transform_format = MultiMesh.TRANSFORM_3D
	many.use_custom_data = true
	many.mesh = quad
	many.instance_count = FLIES
	var reach: float = Catalog.UNLOCKED_GRID / 2.0
	for i: int in FLIES:
		var spot: Vector3 = Vector3(IslandTerrain.CENTER.x + random.randf_range(-reach, reach), random.randf_range(0.6, 2.2), -IslandTerrain.CENTER.y + random.randf_range(-reach, reach))
		many.set_instance_transform(i, Transform3D(Basis.IDENTITY, spot))
		many.set_instance_custom_data(i, Color(random.randf(), 0, 0))
	var node: MultiMeshInstance3D = MultiMeshInstance3D.new()
	node.multimesh = many
	node.material_override = _fly_paint
	node.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	return node


static func _soft_disc() -> GradientTexture2D:
	var fade: Gradient = Gradient.new()
	fade.set_color(0, Color.WHITE)
	fade.set_color(1, Color(1, 1, 1, 0))
	fade.add_point(0.45, Color(1, 1, 1, 0.55))
	var disc: GradientTexture2D = GradientTexture2D.new()
	disc.gradient = fade
	disc.fill = GradientTexture2D.FILL_RADIAL
	disc.fill_from = Vector2(0.5, 0.5)
	disc.fill_to = Vector2(1.0, 0.5)
	disc.width = 128
	disc.height = 128
	return disc
