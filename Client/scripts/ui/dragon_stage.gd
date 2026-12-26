class_name DragonStage
extends PanelContainer
## Rồng 3D trên bục trong hồ sơ, đúng loài và đúng tuổi. Kéo ngang để xoay, chạm để rồng mừng, đang đói thì đòi ăn.

## Thấp nhất; còn chỗ thì khung cao hết cột.
const HEIGHT: float = 260.0
## Lùi máy để rồng còn khoảng trời quanh mình.
const DISTANCE: float = 4.4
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
	back.bg_color = Palette.WOOD_DARK
	# Bậc Phổ thông màu xám nên dùng khung gỗ cho ấm.
	back.border_color = Palette.WOOD if dragon.rarity == "Common" else Palette.RARITY[dragon.rarity]
	back.set_border_width_all(4)
	back.border_width_bottom = 8
	back.set_corner_radius_all(24)
	back.set_content_margin_all(4)
	back.content_margin_bottom = 8
	add_theme_stylebox_override("panel", back)
	custom_minimum_size.y = HEIGHT
	size_flags_horizontal = Control.SIZE_EXPAND_FILL
	size_flags_vertical = Control.SIZE_EXPAND_FILL
	accessibility_name = dragon.display_name(I18n.locale)
	add_child(Vista.behind(dragon.element, 20))
	var scene: DragonDiorama = DragonDiorama.new(dragon, form, DISTANCE)
	scene.keep_whole(0.82)
	add_child(scene)
	_model = scene.model
	var reach: float = scene.reach
	MeshKit.cylinder(_model, Palette.PLANK.lerp(glow, 0.25), reach * 0.7, reach * 0.62, reach * 0.1, Vector3(0, -reach * 0.1, 0))


func shows(dragon: DragonState, form: String) -> bool:
	return dragon.species_id == _species and dragon.age == _age and form == _form and GeneLook.key(dragon.known_genes) == _look


func cheer() -> void:
	_model.play(&"happy")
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
