class_name HatchReveal
extends Control
## Khoảnh khắc trứng nở toàn màn: trứng lắc hai nhịp, sáng một lần, rồng con 3D hiện ra, rồi hai nút. Khoảng 2,5 giây, chạm để tua.
## Loài gặp lần đầu thì hiện bóng đen trước, màu thật dâng từ chân lên rồi rồng cất tiếng (AN12 §8.2).
## Bật Giảm chuyển động thì vào thẳng cảnh cuối.

## Rồng đứng bên trái, lời báo bên phải: cỡ chữ to nhất vẫn không đẩy nút khỏi màn.
const STAGE: float = 440.0
const GAP: int = 40
const RING: float = 430.0
const MOST_GENES: int = 3
## Thần thoại thì cảnh đẩy lại gần một nhịp.
const CLOSER: float = 1.08
## Tia nắng gọn trong quầng sáng để không bị mép màn cắt.
const RAYS: float = 0.84
## Bản rút gọn dừng lại ngắm rồng chừng này giây.
const LINGER: float = 1.3
## Cạnh khung rồng 3D; rộng hơn sân khấu để cánh và đuôi không bị cắt.
const DRAGON: float = 560.0

var _receipt: CommandReceipt
## Trong hướng dẫn: không thẻ, không nút, ngắm rồng một lát rồi tự về đảo.
var _brief: bool
var _tween: Tween
var _stage: Control
var _egg: Control
var _crack: Control
var _glow: TextureRect
var _portrait: DragonDiorama
var _greeted: bool = false
var _info: VBoxContainer
var _actions: BoxContainer
var _details: ScrollContainer
var _title: Label
var _panel: PanelContainer
var _skip: Label
## 0 là bậc thường, 1 Sử thi, 2 Huyền thoại, 3 Thần thoại: bậc càng cao thì lúc nở càng lớn (EMOTIONAL_REWARD_V1 §5).
var _tier: int = 0
var _ring: Panel


func _init(receipt: CommandReceipt, brief: bool = false) -> void:
	_receipt = receipt
	_brief = brief


func _ready() -> void:
	UiKit.fill(self)
	var scrim: ColorRect = ColorRect.new()
	scrim.color = Color(Palette.SCRIM, 0.65)
	UiKit.fill(scrim)
	scrim.gui_input.connect(_on_tap)
	add_child(scrim)
	var row: HBoxContainer = UiKit.row(GAP)
	row.alignment = BoxContainer.ALIGNMENT_CENTER
	UiKit.fill(row)
	row.mouse_filter = Control.MOUSE_FILTER_IGNORE
	add_child(row)
	var spot: Control = Control.new()
	spot.custom_minimum_size = Vector2.ONE * STAGE
	spot.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	spot.mouse_filter = Control.MOUSE_FILTER_IGNORE
	row.add_child(spot)
	_stage = Control.new()
	_stage.size = Vector2.ONE * STAGE
	_stage.pivot_offset = _stage.size / 2
	_stage.mouse_filter = Control.MOUSE_FILTER_IGNORE
	spot.add_child(_stage)
	var dragon: DragonState = _receipt.new_dragon
	_tier = Rarity.index(dragon.rarity) - Rarity.index("Epic") + 1
	var light: Color = RarityGlow.LIGHT.get(dragon.rarity, Palette.HONEY)
	_glow = _make_glow(820, light)
	_center(_glow, 820)
	if _tier >= 3:
		_ring = _make_ring(light)
		_center(_ring, RING)
	_egg = UiKit.egg(dragon.species_id, 300)
	_center(_egg, 300)
	_egg.pivot_offset = Vector2(150, 275)
	_crack = _make_crack(light if _tier >= 1 else Palette.TEXT)
	_egg.add_child(_crack)
	_portrait = DragonDiorama.new(dragon, "", 5.0)
	_portrait.accessibility_name = dragon.display_name(I18n.locale)
	_portrait.size = Vector2.ONE * DRAGON
	# Xà long cuộn đuôi lúc nghỉ nhưng duỗi ngang khi nhảy mừng.
	if Catalog.p1().species(dragon.species_id).family == DragonView.SERPENT:
		_portrait.fit_rotation()
	_portrait.pivot_offset = _portrait.size / 2
	_center(_portrait, DRAGON)
	if _receipt.codex_first:
		_portrait.veil(light)
	_info = _make_info(dragon)
	_info.alignment = BoxContainer.ALIGNMENT_CENTER
	row.add_child(_info)
	_info.visible = not _brief
	if not _brief:
		resized.connect(_fit_info)
		_panel.minimum_size_changed.connect(_fit_info)
		_fit_info()
	_skip = UiKit.label(I18n.t("ui.reveal.skip"), "SceneLabel", HORIZONTAL_ALIGNMENT_CENTER)
	add_child(_skip)
	_skip.set_anchors_and_offsets_preset(Control.PRESET_BOTTOM_WIDE, Control.PRESET_MODE_MINSIZE, 24)
	if Settings.reduced_motion:
		_settle()
	else:
		_play()


func _make_info(dragon: DragonState) -> VBoxContainer:
	var info: VBoxContainer = UiKit.column(10)
	if _tier >= 2:
		_title = UiKit.sized(UiKit.label(I18n.t("rarity." + dragon.rarity), "SceneLabel", HORIZONTAL_ALIGNMENT_CENTER), 40)
		_title.add_theme_color_override("font_color", RarityGlow.LIGHT[dragon.rarity].lightened(0.35))
	else:
		_title = UiKit.label(I18n.t("ui.reveal.title"), "SceneLabel", HORIZONTAL_ALIGNMENT_CENTER)
	info.add_child(_title)
	var card: VBoxContainer = UiKit.column(4)
	card.custom_minimum_size.x = 460
	card.add_child(UiKit.label(dragon.display_name(I18n.locale), "TitleLabel", HORIZONTAL_ALIGNMENT_CENTER))
	var traits: HBoxContainer = UiKit.row(18)
	traits.alignment = BoxContainer.ALIGNMENT_CENTER
	traits.add_child(UiKit.element(dragon.element))
	traits.add_child(UiKit.rarity(dragon.rarity))
	card.add_child(traits)
	var family: String = I18n.name_of(Catalog.p1().family(Catalog.p1().species(dragon.species_id).family).name)
	card.add_child(UiKit.label(I18n.t("ui.hatch.family", {"f": family}), "SoftLabel", HORIZONTAL_ALIGNMENT_CENTER))
	for line: String in birth_lines(dragon, Session.state):
		var note: Label = UiKit.label(line, "SoftLabel", HORIZONTAL_ALIGNMENT_CENTER)
		note.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
		card.add_child(note)
	if _receipt.codex_first:
		card.add_child(UiKit.label(I18n.t("ui.reveal.new_codex"), "NumberLabel", HORIZONTAL_ALIGNMENT_CENTER))
	card.add_child(UiKit.label(I18n.t("ui.reveal.preserved" if _receipt.hatch_preserved else "ui.reveal.active"), "SoftLabel", HORIZONTAL_ALIGNMENT_CENTER))
	_panel = UiKit.panel("WindowPanel", card)
	_details = UiKit.scroll(_panel)
	_details.size_flags_horizontal = Control.SIZE_SHRINK_CENTER
	_details.size_flags_vertical = Control.SIZE_FILL
	info.add_child(_details)
	_actions = BoxContainer.new()
	_actions.mouse_filter = Control.MOUSE_FILTER_IGNORE
	_actions.add_theme_constant_override("separation", 20)
	_actions.alignment = BoxContainer.ALIGNMENT_CENTER
	_actions.add_child(UiKit.button(I18n.t("ui.godot.back_to_island"), Router.clear))
	_actions.add_child(UiKit.button(I18n.t("ui.reveal.profile"), _show_profile, "PrimaryButton"))
	info.add_child(_actions)
	return info


## Giữ nguyên cỡ chữ khi tai thỏ hoặc bản dịch dài làm hai nút không còn vừa một hàng.
func _fit_info() -> void:
	var width := _actions.get_theme_constant("separation")
	for button: Button in _actions.get_children():
		width += ceili(button.get_combined_minimum_size().x)
	_actions.vertical = STAGE + GAP + width > size.x
	# Chỉ cuộn thẻ thông tin. Tên bố mẹ và các dòng gen có thể dài hơn phần còn lại.
	var room := size.y - _title.get_combined_minimum_size().y - _actions.get_combined_minimum_size().y
	room -= 2 * _info.get_theme_constant("separation") + 40.0  # Chừa 20 px trên và dưới.
	_details.custom_minimum_size.y = minf(_panel.get_combined_minimum_size().y, maxf(0.0, room))


## Rồng lai thì nhắc cha mẹ và vài gen đã lộ; rồng hoang không có gì để nhắc.
static func birth_lines(dragon: DragonState, state: IslandState) -> PackedStringArray:
	var out: PackedStringArray = []
	if dragon.parent_ids.is_empty():
		return out
	var parents: PackedStringArray = []
	for id: String in dragon.parent_ids:
		var parent: DragonState = state.dragon(id)
		if parent != null:
			parents.append(parent.display_name(I18n.locale))
	if parents.size() == 2:
		out.append(I18n.t("ui.reveal.parents", {"a": parents[0], "b": parents[1]}))
	var genes: PackedStringArray = []
	for gene: String in GeneRules.known_looks(dragon).slice(0, MOST_GENES):
		genes.append("%s: %s" % [GeneRules.name_of(gene), GeneRules.look_text(dragon, gene)])
	if not genes.is_empty():
		out.append(" · ".join(genes))
	return out


func _play() -> void:
	_crack.modulate.a = 0.0
	_portrait.modulate.a = 0.0
	_portrait.scale = Vector2.ONE * 0.6
	_info.modulate.a = 0.0
	_info.process_mode = Node.PROCESS_MODE_DISABLED
	# Thẻ trong suốt vẫn nằm trên một phần quả trứng và chặn cú chạm để tua.
	_info.mouse_behavior_recursive = Control.MOUSE_BEHAVIOR_DISABLED
	_glow.modulate.a = 0.0
	# Trứng nở ngay giữa màn, xong mới nhường chỗ bên phải cho lời báo.
	if not _brief:
		_stage.position.x = (_info.get_combined_minimum_size().x + GAP) / 2
	_tween = create_tween()
	if _ring != null:
		_ring.modulate.a = 0.0
	if _tier >= 1:
		# Ánh sáng của bậc hiếm lọt ra khỏi trứng ngay khi nó cựa.
		_tween.tween_property(_glow, "modulate:a", 0.3 if _tier == 1 else 0.55, 0.3)
	_knock(0.3, 9.0)
	_tween.tween_property(_crack, "modulate:a", 1.0, 0.08)
	_knock(0.04, 13.0)
	_tween.tween_property(_glow, "modulate:a", 1.0, 0.2)
	_tween.parallel().tween_property(_egg, "modulate:a", 0.0, 0.2)
	_tween.parallel().tween_property(_egg, "scale", Vector2.ONE * 1.15, 0.2)
	_tween.tween_property(_portrait, "scale", Vector2.ONE, 0.36).set_trans(Tween.TRANS_BACK).set_ease(Tween.EASE_OUT)
	_tween.parallel().tween_property(_portrait, "modulate:a", 1.0, 0.2)
	var rays: Control = _glow.get_child(0)
	rays.scale = Vector2.ONE * 0.6
	_tween.parallel().tween_property(rays, "scale", Vector2.ONE, 0.5).set_trans(Tween.TRANS_CUBIC).set_ease(Tween.EASE_OUT)
	if _ring != null:
		_ring.scale = Vector2.ONE * 0.4
		_tween.parallel().tween_property(_ring, "scale", Vector2.ONE, 0.5).set_trans(Tween.TRANS_CUBIC).set_ease(Tween.EASE_OUT)
		_tween.parallel().tween_property(_ring, "modulate:a", 1.0, 0.2)
		_tween.parallel().tween_property(_stage, "scale", Vector2.ONE * CLOSER, 0.5).set_trans(Tween.TRANS_SINE)
	if _receipt.codex_first:
		_tween.tween_property(_portrait.material, "shader_parameter/risen", 1.0, 0.5).set_delay(0.35)
	_tween.tween_callback(_greet)
	_tween.tween_property(_stage, "position:x", 0.0, 0.35).set_trans(Tween.TRANS_CUBIC).set_ease(Tween.EASE_OUT)
	_tween.parallel().tween_property(_info, "modulate:a", 1.0, 0.35)
	_tween.parallel().tween_property(_glow, "modulate:a", 0.7, 0.35)
	_tween.finished.connect(_settle)


func _knock(pause: float, degrees: float) -> void:
	_tween.tween_interval(pause)
	for part: float in [1.0, -0.8, 0.5, 0.0]:
		_tween.tween_property(_egg, "rotation_degrees", degrees * part, 0.1).set_trans(Tween.TRANS_SINE)


## Lùi lúc đang diễn cũng là tua.
func on_back() -> bool:
	if _tween == null or not _tween.is_running():
		return false
	_skip_ahead()
	return true


func _skip_ahead() -> void:
	_tween.kill()
	_settle()


## Rồng con mừng và cất tiếng, một lần thôi.
func _greet() -> void:
	if _greeted:
		return
	_greeted = true
	_portrait.model.play(&"happy")
	AudioManager.play_dragon(_receipt.new_dragon.species_id, _receipt.new_dragon.age)


func _settle() -> void:
	_stage.position.x = 0.0
	_egg.hide()
	_skip.hide()
	_glow.modulate.a = 0.7
	(_glow.get_child(0) as Control).scale = Vector2.ONE
	_portrait.modulate.a = 1.0
	_portrait.scale = Vector2.ONE
	_portrait.unveil()
	_greet()
	_info.modulate.a = 1.0
	_info.process_mode = Node.PROCESS_MODE_INHERIT
	_info.mouse_behavior_recursive = Control.MOUSE_BEHAVIOR_INHERITED
	if _ring != null:
		_ring.scale = Vector2.ONE
		_ring.modulate.a = 1.0
	AudioManager.play(AudioManager.Cue.HATCH_RARE if _tier >= 2 else AudioManager.Cue.HATCH)
	if _brief:
		create_tween().tween_callback(Router.clear).set_delay(LINGER)


func _show_profile() -> void:
	Router.clear()
	Router.open("dragon", {"id": _receipt.new_dragon.id})


func _on_tap(event: InputEvent) -> void:
	if event is InputEventMouseButton and event.is_released() and _tween != null and _tween.is_running():
		_skip_ahead()


func _center(node: Control, side: float) -> void:
	node.position = Vector2.ONE * (STAGE - side) / 2
	_stage.add_child(node)


## Vết nứt gãy khúc ngang vỏ, có hai nhánh; vẽ theo cỡ trứng 300.
static func _make_crack(color: Color) -> Control:
	var node: Control = Control.new()
	node.mouse_filter = Control.MOUSE_FILTER_IGNORE
	for points: PackedVector2Array in [
		PackedVector2Array([Vector2(74, 140), Vector2(98, 158), Vector2(114, 134), Vector2(138, 164), Vector2(158, 138), Vector2(180, 168), Vector2(200, 144), Vector2(226, 160)]),
		PackedVector2Array([Vector2(138, 164), Vector2(132, 186), Vector2(144, 204)]),
		PackedVector2Array([Vector2(158, 138), Vector2(166, 116), Vector2(156, 100)]),
	] as Array[PackedVector2Array]:
		var line: Line2D = Line2D.new()
		line.points = points
		line.width = 5.0
		line.default_color = color
		line.joint_mode = Line2D.LINE_JOINT_ROUND
		line.begin_cap_mode = Line2D.LINE_CAP_ROUND
		line.end_cap_mode = Line2D.LINE_CAP_ROUND
		line.antialiased = true
		node.add_child(line)
	return node


static func _make_ring(light: Color) -> Panel:
	var line: StyleBoxFlat = StyleBoxFlat.new()
	line.draw_center = false
	line.border_color = Color(light.lightened(0.4), 0.85)
	line.set_border_width_all(6)
	line.set_corner_radius_all(roundi(RING / 2))
	line.corner_detail = 24
	line.shadow_color = Color(light, 0.35)
	line.shadow_size = 14
	var node: Panel = Panel.new()
	node.add_theme_stylebox_override("panel", line)
	node.size = Vector2.ONE * RING
	node.pivot_offset = node.size / 2
	node.mouse_filter = Control.MOUSE_FILTER_IGNORE
	return node


static func _make_glow(side: float, light: Color) -> TextureRect:
	var ramp: Gradient = Gradient.new()
	ramp.set_color(0, Color(light, 0.75))
	ramp.set_color(1, Color(light, 0.0))
	var texture: GradientTexture2D = GradientTexture2D.new()
	texture.gradient = ramp
	texture.fill = GradientTexture2D.FILL_RADIAL
	texture.fill_from = Vector2(0.5, 0.5)
	texture.fill_to = Vector2(1.0, 0.5)
	texture.width = 256
	texture.height = 256
	var glow: TextureRect = UiKit.image(texture, side)
	# Tia nắng trắng trong ảnh, nhuộm theo ánh sáng của bậc hiếm.
	var rays: TextureRect = UiKit.image(Art.texture("fx.hatch.rays"), side * RAYS)
	rays.position = Vector2.ONE * side * (1.0 - RAYS) / 2
	rays.pivot_offset = rays.size / 2
	rays.modulate = Color(light.lightened(0.3), 0.5)
	glow.add_child(rays)
	return glow
