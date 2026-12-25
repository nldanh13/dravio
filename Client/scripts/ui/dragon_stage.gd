class_name DragonStage
extends PanelContainer
## Rồng 3D trên bục trong hồ sơ, đúng loài và đúng tuổi. Kéo ngang để xoay, chạm để rồng mừng, đang đói thì đòi ăn.

const HEIGHT: float = 300.0
const TURN: float = 0.5
## Ngón tay đi quá chừng này thì là kéo, không phải chạm.
const TAP_SLOP: float = 12.0

## Đang đói thì chạm vào sẽ đòi ăn.
var hungry: bool = false
var _species: String
var _age: DragonState.Age
var _form: String
var _look: String
var _model: DragonModel
var _travel: float = 0.0


func _init(dragon: DragonState, form: String) -> void:
	_form = form
	_species = dragon.species_id
	_age = dragon.age
	_look = GeneLook.key(dragon.known_genes)
	var glow: Color = Palette.ELEMENTS.get(dragon.element, Palette.PLANK)
	var back: StyleBoxFlat = StyleBoxFlat.new()
	back.bg_color = Palette.PANEL.lerp(glow, 0.3)
	back.border_color = Palette.RARITY[dragon.rarity]
	back.set_border_width_all(4)
	back.border_width_bottom = 8
	back.set_corner_radius_all(24)
	back.set_content_margin_all(4)
	back.content_margin_bottom = 8
	add_theme_stylebox_override("panel", back)
	custom_minimum_size.y = HEIGHT
	size_flags_horizontal = Control.SIZE_EXPAND_FILL
	accessibility_name = dragon.display_name(I18n.locale)
	var host: SubViewportContainer = SubViewportContainer.new()
	host.stretch = true
	host.mouse_filter = Control.MOUSE_FILTER_IGNORE
	add_child(host)
	var view: SubViewport = SubViewport.new()
	view.own_world_3d = true
	view.transparent_bg = true
	view.msaa_3d = Viewport.MSAA_DISABLED if Gpu.is_software() else Viewport.MSAA_4X
	host.add_child(view)
	_model = DragonModel.new(_species, _age, _form, dragon.known_genes)
	RarityGlow.dress(_model, dragon)
	_model.rotation_degrees.y = 28
	view.add_child(_model)
	var reach: float = maxf(_model.height, 1.4)
	MeshKit.cylinder(_model, Palette.PLANK.lerp(glow, 0.25), reach * 0.7, reach * 0.62, reach * 0.1, Vector3(0, -reach * 0.1, 0))
	var sun: DirectionalLight3D = DirectionalLight3D.new()
	sun.rotation_degrees = Vector3(-45, 25, 0)
	sun.light_energy = 0.7
	view.add_child(sun)
	var camera: Camera3D = Camera3D.new()
	camera.fov = 24
	camera.environment = Environment.new()
	camera.environment.background_mode = Environment.BG_COLOR
	camera.environment.background_color = Color.TRANSPARENT
	camera.environment.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	camera.environment.ambient_light_color = Color.WHITE
	camera.environment.ambient_light_energy = 0.55
	var middle: Vector3 = Vector3(0, reach * 0.4, 0)
	camera.look_at_from_position(middle + Vector3(0, 0.3, 1).normalized() * reach * 3.8, middle)
	view.add_child(camera)


func shows(dragon: DragonState, form: String) -> bool:
	return dragon.species_id == _species and dragon.age == _age and form == _form and GeneLook.key(dragon.known_genes) == _look


func cheer() -> void:
	_model.play(&"happy")
	AudioManager.play_dragon(_species, _age)


## Khoe hình vừa tiến hóa.
func pose() -> void:
	_model.play(&"evolve_pose")
	AudioManager.play_dragon(_species, _age)


func _gui_input(event: InputEvent) -> void:
	if event is InputEventMouseMotion and (event as InputEventMouseMotion).button_mask & MOUSE_BUTTON_MASK_LEFT:
		var step: float = (event as InputEventMouseMotion).relative.x
		_travel += absf(step)
		_model.rotation_degrees.y += step * TURN
	elif event is InputEventMouseButton and (event as InputEventMouseButton).button_index == MOUSE_BUTTON_LEFT:
		if event.is_pressed():
			_travel = 0.0
		elif _travel < TAP_SLOP and hungry:
			_model.play(&"beg_food")
			AudioManager.play_weary_dragon(_species, _age)
		elif _travel < TAP_SLOP:
			cheer()
