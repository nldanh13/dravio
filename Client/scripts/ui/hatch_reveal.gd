class_name HatchReveal
extends Control
## Khoảnh khắc trứng nở toàn màn: trứng lắc hai nhịp, sáng một lần, rồng hiện, rồi hai nút. Khoảng 2,5 giây, chạm để tua.
## Bật Giảm chuyển động thì vào thẳng cảnh cuối.

const RING: float = 310.0
## Thần thoại thì cảnh đẩy lại gần một nhịp.
const CLOSER: float = 1.08

var _receipt: CommandReceipt
var _tween: Tween
var _stage: Control
var _egg: Control
var _glow: TextureRect
var _portrait: Control
var _info: VBoxContainer
var _skip: Label
## 0 là bậc thường, 1 Sử thi, 2 Huyền thoại, 3 Thần thoại: bậc càng cao thì lúc nở càng lớn (EMOTIONAL_REWARD_V1 §5).
var _tier: int = 0
var _ring: Panel


func _init(receipt: CommandReceipt) -> void:
	_receipt = receipt


func _ready() -> void:
	UiKit.fill(self)
	var scrim: ColorRect = ColorRect.new()
	scrim.color = Color(Palette.SCRIM, 0.65)
	UiKit.fill(scrim)
	scrim.gui_input.connect(_on_tap)
	add_child(scrim)
	var column: VBoxContainer = UiKit.column(14)
	column.alignment = BoxContainer.ALIGNMENT_CENTER
	UiKit.fill(column)
	add_child(column)
	_stage = Control.new()
	_stage.custom_minimum_size = Vector2(280, 280)
	_stage.size_flags_horizontal = Control.SIZE_SHRINK_CENTER
	_stage.mouse_filter = Control.MOUSE_FILTER_IGNORE
	column.add_child(_stage)
	var dragon: DragonState = _receipt.new_dragon
	_tier = Rarity.index(dragon.rarity) - Rarity.index("Epic") + 1
	var light: Color = RarityGlow.LIGHT.get(dragon.rarity, Palette.HONEY)
	_glow = _make_glow(620, light)
	_center(_glow, 620)
	if _tier >= 3:
		_ring = _make_ring(light)
		_center(_ring, RING)
	_egg = UiKit.egg(dragon.species_id, 240)
	_center(_egg, 240)
	_egg.pivot_offset = Vector2(120, 220)
	_portrait = UiKit.dragon(dragon, 250)
	_center(_portrait, 250)
	_portrait.pivot_offset = Vector2(125, 125)
	_info = _make_info(dragon)
	column.add_child(_info)
	_skip = UiKit.label(I18n.t("ui.reveal.skip"), "SceneLabel", HORIZONTAL_ALIGNMENT_CENTER)
	_skip.set_anchors_and_offsets_preset(Control.PRESET_BOTTOM_WIDE)
	_skip.position.y -= 24
	add_child(_skip)
	if Settings.reduced_motion:
		_settle()
	else:
		_play()


func _make_info(dragon: DragonState) -> VBoxContainer:
	var info: VBoxContainer = UiKit.column(10)
	var title: Label = UiKit.label(I18n.t("ui.reveal.title"), "SceneLabel", HORIZONTAL_ALIGNMENT_CENTER)
	if _tier >= 2:
		# Tên bậc đứng thay lời báo, để các nút không bị đẩy khỏi màn.
		title = UiKit.sized(UiKit.label(I18n.t("rarity." + dragon.rarity), "SceneLabel", HORIZONTAL_ALIGNMENT_CENTER), 40)
		title.add_theme_color_override("font_color", RarityGlow.LIGHT[dragon.rarity].lightened(0.35))
	info.add_child(title)
	var card: VBoxContainer = UiKit.column(4)
	card.custom_minimum_size.x = 460
	card.add_child(UiKit.label(dragon.display_name(I18n.locale), "TitleLabel", HORIZONTAL_ALIGNMENT_CENTER))
	var traits: HBoxContainer = UiKit.row(18)
	traits.alignment = BoxContainer.ALIGNMENT_CENTER
	traits.add_child(UiKit.element(dragon.element))
	traits.add_child(UiKit.rarity(dragon.rarity))
	card.add_child(traits)
	if _receipt.codex_first:
		card.add_child(UiKit.label(I18n.t("ui.reveal.new_codex"), "NumberLabel", HORIZONTAL_ALIGNMENT_CENTER))
	card.add_child(UiKit.label(I18n.t("ui.reveal.preserved" if _receipt.hatch_preserved else "ui.reveal.active"), "SoftLabel", HORIZONTAL_ALIGNMENT_CENTER))
	var panel: PanelContainer = UiKit.panel("WindowPanel", card)
	panel.size_flags_horizontal = Control.SIZE_SHRINK_CENTER
	info.add_child(panel)
	var actions: HBoxContainer = UiKit.row(20)
	actions.alignment = BoxContainer.ALIGNMENT_CENTER
	actions.add_child(UiKit.button(I18n.t("ui.godot.back_to_island"), Router.clear))
	actions.add_child(UiKit.button(I18n.t("ui.reveal.profile"), _show_profile, "PrimaryButton"))
	info.add_child(actions)
	return info


func _play() -> void:
	_portrait.modulate.a = 0.0
	_portrait.scale = Vector2.ONE * 0.6
	_info.modulate.a = 0.0
	_info.process_mode = Node.PROCESS_MODE_DISABLED
	_glow.modulate.a = 0.0
	_tween = create_tween()
	if _ring != null:
		_ring.modulate.a = 0.0
	if _tier >= 1:
		# Ánh sáng của bậc hiếm lọt ra khỏi trứng ngay khi nó cựa.
		_tween.tween_property(_glow, "modulate:a", 0.3 if _tier == 1 else 0.55, 0.3)
	_knock(0.3, 9.0)
	_knock(0.12, 13.0)
	_tween.tween_property(_glow, "modulate:a", 1.0, 0.2)
	_tween.parallel().tween_property(_egg, "modulate:a", 0.0, 0.2)
	_tween.parallel().tween_property(_egg, "scale", Vector2.ONE * 1.15, 0.2)
	_tween.tween_property(_portrait, "scale", Vector2.ONE, 0.36).set_trans(Tween.TRANS_BACK).set_ease(Tween.EASE_OUT)
	_tween.parallel().tween_property(_portrait, "modulate:a", 1.0, 0.2)
	if _ring != null:
		_ring.scale = Vector2.ONE * 0.4
		_tween.parallel().tween_property(_ring, "scale", Vector2.ONE, 0.5).set_trans(Tween.TRANS_CUBIC).set_ease(Tween.EASE_OUT)
		_tween.parallel().tween_property(_ring, "modulate:a", 1.0, 0.2)
		_stage.pivot_offset = _stage.size / 2
		_tween.parallel().tween_property(_stage, "scale", Vector2.ONE * CLOSER, 0.5).set_trans(Tween.TRANS_SINE)
	_tween.tween_property(_info, "modulate:a", 1.0, 0.35)
	_tween.parallel().tween_property(_glow, "modulate:a", 0.7, 0.35)
	_tween.finished.connect(_settle)


func _knock(pause: float, degrees: float) -> void:
	_tween.tween_interval(pause)
	for part: float in [1.0, -0.8, 0.5, 0.0]:
		_tween.tween_property(_egg, "rotation_degrees", degrees * part, 0.1).set_trans(Tween.TRANS_SINE)


func _settle() -> void:
	_egg.hide()
	_skip.hide()
	_glow.modulate.a = 0.7
	_portrait.modulate.a = 1.0
	_portrait.scale = Vector2.ONE
	_info.modulate.a = 1.0
	_info.process_mode = Node.PROCESS_MODE_INHERIT
	if _ring != null:
		_ring.scale = Vector2.ONE
		_ring.modulate.a = 1.0
	AudioManager.play(AudioManager.Cue.HATCH)
	if _tier >= 2:
		AudioManager.play(AudioManager.Cue.LEVEL_UP)


func _show_profile() -> void:
	Router.clear()
	Router.open("dragon", {"id": _receipt.new_dragon.id})


func _on_tap(event: InputEvent) -> void:
	if event is InputEventMouseButton and event.is_released() and _tween != null and _tween.is_running():
		_tween.kill()
		_settle()


func _center(node: Control, side: float) -> void:
	node.position = Vector2(140, 140) - Vector2.ONE * side / 2
	_stage.add_child(node)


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
	return UiKit.image(texture, side)
