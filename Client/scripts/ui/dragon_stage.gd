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
var _rarity: String
var _element: String
var _model: DragonModel
var _pressed_at := Vector2.INF
var _travel: float = 0.0


func _init(dragon: DragonState, form: String) -> void:
	_form = form
	_species = dragon.species_id
	_age = dragon.age
	_look = GeneLook.key(dragon.known_genes)
	_rarity = dragon.rarity
	_element = dragon.element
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
	# Chừa đỉnh khung cho cú nhảy mừng, kể cả cặp sừng dài.
	var distance := DISTANCE if dragon.known_genes.get("horn", "") in GeneLook.PLAIN else 4.5
	# Mào Vũ Long trưởng thành vươn cao nhất khi quay ngang ở nhịp nhảy thứ hai.
	if _species == "DRG_021" and _age == DragonState.Age.ADULT:
		distance = 4.9
	# Khi quay lưng và nhảy mừng, đèn trên đầu con non vươn cao hơn sừng.
	if _species == "DRG_030" and _age == DragonState.Age.BABY:
		distance += 0.2
	var scene: DragonDiorama = DragonDiorama.new(dragon, form, distance)
	scene.keep_whole(0.82)
	add_child(scene)
	var long_tail := not GeneLook.PLAIN.has(dragon.known_genes.get("tail", ""))
	var extra_sweep := 0.0
	if _species == "DRG_018" and long_tail:
		extra_sweep = 0.05
	elif _species == "DRG_030":
		# Đuôi bung khỏi dáng nghỉ khi nhảy. Chỉ lùi máy khi khung hẹp.
		extra_sweep = 0.38 if long_tail else 0.35
	scene.fit_rotation(extra_sweep)
	_model = scene.model
	var reach: float = scene.reach
	MeshKit.cylinder(_model, Palette.PLANK.lerp(glow, 0.25), reach * 0.7, reach * 0.62, reach * 0.1, Vector3(0, -reach * 0.1, 0))


func shows(dragon: DragonState, form: String) -> bool:
	# Hai cá thể cùng loài và tuổi vẫn có thể khác màu nền, khung và viền sáng.
	return dragon.species_id == _species and dragon.age == _age and form == _form \
			and dragon.rarity == _rarity and dragon.element == _element and GeneLook.key(dragon.known_genes) == _look


func cheer() -> void:
	_model.play(&"happy")
	AudioManager.play_dragon(_species, _age)


func _notification(what: int) -> void:
	# Khi đổi tab, khung rồng được gỡ khỏi cây rồi dùng lại.
	if what in [NOTIFICATION_EXIT_TREE, NOTIFICATION_APPLICATION_PAUSED, NOTIFICATION_APPLICATION_FOCUS_OUT]:
		_pressed_at = Vector2.INF


func _gui_input(event: InputEvent) -> void:
	if event is InputEventMouseMotion:
		var motion: InputEventMouseMotion = event
		if _pressed_at != Vector2.INF and motion.button_mask & MOUSE_BUTTON_MASK_LEFT:
			# Kéo theo hướng nào cũng ngắt cú chạm, chỉ phần ngang làm rồng xoay.
			_travel += motion.relative.length()
			_model.rotation_degrees.y += motion.relative.x * TURN
	elif event is InputEventMouseButton and event.button_index == MOUSE_BUTTON_LEFT:
		var button: InputEventMouseButton = event
		if button.pressed:
			_pressed_at = button.position
			_travel = 0.0
			return
		var start := _pressed_at
		_pressed_at = Vector2.INF
		if button.canceled or start == Vector2.INF or not Rect2(Vector2.ZERO, size).has_point(button.position):
			return
		if _travel >= TAP_SLOP or start.distance_to(button.position) >= TAP_SLOP:
			return
		if hungry:
			_model.play(&"beg_food")
			AudioManager.play_weary_dragon(_species, _age)
		else:
			cheer()
