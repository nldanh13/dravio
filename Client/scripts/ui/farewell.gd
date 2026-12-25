class_name Farewell
extends Control
## Cảnh tiễn rồng về tự nhiên (IMP §5): rồng cúi chào bên bờ, quay lưng rồi bay ra khơi. Khoảng ba giây, chạm để bỏ qua.
## Bật Giảm chuyển động thì rồng đứng yên bên bờ với cùng một lời.

const BOW: float = 1.1
const TURN: float = 0.4
const FLIGHT: float = 1.7
const LINGER: float = 0.5
const STILL: float = 2.0
## Lên trời hoàng hôn: màu đỉnh trời rồi màu chân trời.
const SKY: Color = Color("7cc3ea")
const HORIZON: Color = Color("ffe2b0")
const WATER: Color = Color("5fb2bd")
const FAR: float = 60.0
const SHORE_Y: float = 0.12
const SAND_HEIGHT: float = 0.32

static var _pending_sky: Sky

var _dragon: DragonState
var _model: DragonModel
var _line: Label


func _init(dragon: DragonState) -> void:
	_dragon = dragon


func _ready() -> void:
	UiKit.fill(self)
	var frame := TextureRect.new()
	frame.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	frame.mouse_filter = Control.MOUSE_FILTER_STOP
	UiKit.fill(frame)
	frame.gui_input.connect(_on_tap)
	add_child(frame)
	var view: SubViewport = SubViewport.new()
	view.own_world_3d = true
	view.msaa_3d = Viewport.MSAA_DISABLED if Gpu.is_software() else Viewport.MSAA_4X
	frame.add_child(view)
	frame.texture = view.get_texture()
	get_viewport().size_changed.connect(_resize_shore.bind(view))
	_resize_shore(view)
	_build(view)
	_line = UiKit.label(I18n.t("ui.release.gone", {"name": _dragon.display_name(I18n.locale)}), "SceneLabel", HORIZONTAL_ALIGNMENT_CENTER)
	UiKit.sized(_line, 40)
	_line.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	var foot: VBoxContainer = UiKit.column(0)
	foot.alignment = BoxContainer.ALIGNMENT_END
	foot.mouse_filter = Control.MOUSE_FILTER_IGNORE
	add_child(foot)
	foot.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT, Control.PRESET_MODE_MINSIZE, 40)
	foot.add_child(_line)
	AudioManager.play_dragon(_dragon.species_id, _dragon.age)
	if Settings.reduced_motion:
		create_tween().tween_callback(_leave).set_delay(STILL)
	else:
		_play()


## Dựng theo số pixel của cảnh đảo, giữ ít nhất độ nét cũ ở mức Thấp.
func _resize_shore(view: SubViewport) -> void:
	var screen := get_viewport()
	var density := screen.get_stretch_transform().get_scale() * screen.scaling_3d_scale
	view.size = Vector2i((screen.get_visible_rect().size * density.max(Vector2.ONE)).round())


func _build(view: SubViewport) -> void:
	_model = DragonModel.new(_dragon.species_id, _dragon.age, _dragon.form, _dragon.known_genes)
	RarityGlow.dress(_model, _dragon)
	_model.position.y = SHORE_Y
	_model.rotation_degrees.y = 24
	view.add_child(_model)
	var size: float = maxf(_model.height, 1.4)
	var shore: Node3D = Node3D.new()
	view.add_child(shore)
	MeshKit.box(shore, WATER, Vector3(400, 0.02, 400), Vector3(0, -0.3, 0))
	var middle: Vector3 = Vector3(0, 0, size * 0.7)
	for disc: MeshInstance3D in [
		MeshKit.cylinder(shore, Palette.SEA_FOAM, size * 2.7, size * 2.6, 0.1, middle + Vector3.DOWN * 0.24),
		MeshKit.cylinder(shore, Palette.SAND, size * 2.5, size * 2.2, SAND_HEIGHT, middle + Vector3.UP * (SHORE_Y - SAND_HEIGHT)),
	] as Array[MeshInstance3D]:
		(disc.mesh as CylinderMesh).radial_segments = 64
	for cloud: Vector3 in [Vector3(-26, 13, -70), Vector3(-19, 11.5, -72), Vector3(24, 17, -80), Vector3(33, 15.5, -78)] as Array[Vector3]:
		MeshKit.ball(shore, Palette.PANEL, Vector3(16, 3.4, 5), cloud)
	var sun: DirectionalLight3D = DirectionalLight3D.new()
	sun.rotation_degrees = Vector3(-40, 25, 0)
	sun.light_energy = 0.75
	view.add_child(sun)
	var camera: Camera3D = Camera3D.new()
	camera.fov = 34
	camera.far = 200
	var air: Environment = Environment.new()
	air.sky = _shore_sky()
	air.background_mode = Environment.BG_SKY
	air.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	air.ambient_light_color = Color.WHITE
	air.ambient_light_energy = 0.55
	camera.environment = air
	camera.look_at_from_position(Vector3(0, size * 1.1, size * 3.9), Vector3(0, size * 0.72, 0))
	view.add_child(camera)


## Đóng cảnh trước lần vẽ đầu có thể làm GLES3 mất dấu texture của bầu trời.
## Giữ chung đến hết khung này. Sau đó chỉ cảnh còn mở mới giữ bầu trời.
static func _shore_sky() -> Sky:
	if _pending_sky != null:
		return _pending_sky
	var dome: ProceduralSkyMaterial = ProceduralSkyMaterial.new()
	dome.sky_top_color = SKY
	dome.sky_horizon_color = HORIZON
	dome.ground_horizon_color = HORIZON
	dome.ground_bottom_color = Palette.SEA
	dome.sun_angle_max = 0.0
	dome.sky_energy_multiplier = 1.15
	_pending_sky = Sky.new()
	_pending_sky.sky_material = dome
	RenderingServer.frame_post_draw.connect(func() -> void: _pending_sky = null, CONNECT_ONE_SHOT)
	return _pending_sky


func _play() -> void:
	_line.modulate.a = 0.0
	_model.play(&"greet_bow", _model.duration(&"greet_bow") / BOW)
	var from: Vector3 = _model.position
	var tween: Tween = create_tween()
	tween.tween_interval(BOW)
	tween.tween_callback(_model.play.bind(&"happy", 1.2))
	tween.tween_property(_model, "rotation_degrees:y", 172.0, TURN).set_trans(Tween.TRANS_SINE)
	tween.tween_callback(_model.lift_off)
	tween.tween_property(_line, "modulate:a", 1.0, 0.3)
	tween.parallel().tween_method(func(t: float) -> void:
		_model.position = from + Vector3(7.0 * t * t, 9.0 * sin(t * PI * 0.5) * t, -FAR * t * t)
		_model.rotation_degrees.x = 24.0 * minf(1.0, t * 3.0), 0.0, 1.0, FLIGHT)
	tween.tween_callback(_leave).set_delay(LINGER)


func _on_tap(event: InputEvent) -> void:
	if event is InputEventMouseButton and event.is_released():
		_leave()


func _leave() -> void:
	# Người chơi có thể vừa lùi về đảo hoặc đã mở màn khác.
	if Router.is_open("farewell"):
		Router.clear()
