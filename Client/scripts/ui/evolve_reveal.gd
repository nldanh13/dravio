class_name EvolveReveal
extends Control
## Khoảnh khắc nhận hình mới toàn màn: rồng cuộn trong kén, kén trắng xóa rồi vỡ, hình mới khoe dáng, sau đó là thẻ trước và sau (AN12 §2, D08.15).
## Khoảng ba giây, chạm để tua. Bật Giảm chuyển động thì vào thẳng cảnh cuối.

const STAGE: float = 520.0
const PORTRAIT: float = 118.0
## Chữ to hơn thường thì ảnh thu lại, chữ lớn thì bỏ hẳn: rồng thật đang đứng ngay bên cạnh, các dòng số và hai nút cần chỗ hơn.
const SMALL_PORTRAIT: float = 72.0
const HOLD: float = 0.7
const WHITEN: float = 0.45
const ADMIRE: float = 0.9

## "before" và "after": cùng một con rồng ngay trước và ngay sau khi đổi hình.
var args: Dictionary = {}
var _before: DragonState
var _after: DragonState
var _tween: Tween
var _stage: Control
var _scene: DragonDiorama
var _cocoon: Cocoon
var _info: Control
var _skip: Label
var _changed: bool = false


func _ready() -> void:
	_before = args["before"]
	_after = args["after"]
	UiKit.fill(self)
	var scrim: ColorRect = ColorRect.new()
	scrim.color = Color(Palette.SCRIM, 0.8)
	UiKit.fill(scrim)
	scrim.gui_input.connect(_on_tap)
	add_child(scrim)
	var row: HBoxContainer = UiKit.row(30)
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
	_stage.mouse_filter = Control.MOUSE_FILTER_IGNORE
	spot.add_child(_stage)
	_scene = DragonDiorama.new(_before, _before.form, 5.0)
	_scene.accessibility_name = _after.display_name(I18n.locale)
	UiKit.fill(_scene)
	_stage.add_child(_scene)
	_scene.model.rest = &"sleep"
	_cocoon = Cocoon.new(_scene.model, _after.element)
	_scene.model.add_sibling(_cocoon)
	_info = _make_info()
	row.add_child(_info)
	_skip = UiKit.label(I18n.t("ui.reveal.skip"), "SceneLabel", HORIZONTAL_ALIGNMENT_CENTER)
	add_child(_skip)
	_skip.set_anchors_and_offsets_preset(Control.PRESET_BOTTOM_WIDE, Control.PRESET_MODE_MINSIZE, 24)
	if Settings.reduced_motion:
		_settle()
	else:
		_play()


func _make_info() -> VBoxContainer:
	var node: Catalog.Evolution = Catalog.p1().evolution(_after.form)
	var info: VBoxContainer = UiKit.column(10)
	info.alignment = BoxContainer.ALIGNMENT_CENTER
	info.add_child(UiKit.sized(UiKit.label(I18n.t("ui.evo.switch.done" if EvolutionRules.is_switch(_before, node) else "ui.evo.revealed"), "SceneLabel", HORIZONTAL_ALIGNMENT_CENTER), 36))
	var card: VBoxContainer = UiKit.column(8)
	card.custom_minimum_size.x = 480
	# Rồng chưa đặt tên riêng thì tên hình bên dưới đã đủ; chữ to thì nhường chỗ cho hai nút.
	var title: String = _after.display_name(I18n.locale)
	if title != EvolutionRules.name_of(node.id) and Settings.text_scale <= 1.0:
		card.add_child(UiKit.label(title, "TitleLabel", HORIZONTAL_ALIGNMENT_CENTER))
	var forms: HBoxContainer = UiKit.row(14)
	forms.alignment = BoxContainer.ALIGNMENT_CENTER
	forms.add_child(_form(_before, EvolutionRules.name_of(_before.form) if EvolutionRules.is_switch(_before, node) else EvolutionRules.before(node), "SoftLabel"))
	var arrow: Label = UiKit.label("→", "TitleLabel")
	arrow.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	forms.add_child(arrow)
	forms.add_child(_form(_after, EvolutionRules.name_of(node.id), "NumberLabel"))
	card.add_child(forms)
	for line: PackedStringArray in changes(_before, _after):
		card.add_child(UiKit.fact(line[0], line[1]))
	var gifts: Array[Reward] = args.get("gifts", [] as Array[Reward])
	if not gifts.is_empty():
		card.add_child(_gift_line(gifts))
	var panel: PanelContainer = UiKit.panel("WindowPanel", card)
	panel.size_flags_horizontal = Control.SIZE_SHRINK_CENTER
	info.add_child(panel)
	var actions: HBoxContainer = UiKit.row(20)
	actions.alignment = BoxContainer.ALIGNMENT_CENTER
	actions.add_child(UiKit.button(I18n.t("ui.godot.back_to_island"), Router.clear))
	actions.add_child(UiKit.button(I18n.t("ui.reveal.profile"), _show_profile, "PrimaryButton"))
	info.add_child(actions)
	return info


static func _form(dragon: DragonState, title: String, style: String) -> Control:
	var column: VBoxContainer = UiKit.column(4)
	if not Settings.is_large_text():
		column.add_child(UiKit.dragon(dragon, SMALL_PORTRAIT if Settings.text_scale > 1.0 else PORTRAIT))
	var caption: Label = UiKit.label(title, style, HORIZONTAL_ALIGNMENT_CENTER)
	caption.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	caption.custom_minimum_size.x = 200
	column.add_child(caption)
	return column


## Quà gọn trong một hàng: thẻ còn phải nhường chỗ cho hai nút bên dưới.
static func _gift_line(gifts: Array[Reward]) -> Control:
	var line: HBoxContainer = UiKit.row(14)
	var title: Label = UiKit.label(I18n.t("ui.evo.gifts_short"), "SoftLabel")
	title.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	line.add_child(title)
	for gift: Reward in gifts:
		var pair: HBoxContainer = UiKit.row(5)
		pair.accessibility_name = "%s ×%s" % [UiKit.reward_name(gift), I18n.number(gift.qty)]
		pair.add_child(UiKit.reward_icon(gift, 34))
		pair.add_child(UiKit.label("+" + I18n.number(gift.qty), "NumberLabel"))
		line.add_child(pair)
	return line


## Những con số đã thật sự đổi, tên rồi "trước → sau"; máy chủ chưa gửi chỉ số thì chỉ còn trần cấp.
static func changes(before: DragonState, after: DragonState) -> Array[PackedStringArray]:
	var out: Array[PackedStringArray] = []
	if before.level != after.level:
		out.append(PackedStringArray([I18n.t("ui.reveal.level"), "%d → %d" % [before.level, after.level]]))
	if before.stats != null and after.stats != null:
		for stat: String in Catalog.p1().evolution(after.form).gains:
			var had: int = StatRules.total(before.stats, stat)
			var has: int = StatRules.total(after.stats, stat)
			if had != has:
				out.append(PackedStringArray([I18n.t("ui.stat." + stat), "%s → %s" % [I18n.number(had), I18n.number(has)]]))
	if EvolutionRules.level_cap(before) != EvolutionRules.level_cap(after):
		out.append(PackedStringArray([I18n.t("ui.evo.cap"), "%d → %d" % [EvolutionRules.level_cap(before), EvolutionRules.level_cap(after)]]))
	return out


func _play() -> void:
	_scene.fit_cocoon(_cocoon)
	_info.modulate.a = 0.0
	_info.process_mode = Node.PROCESS_MODE_DISABLED
	# Thẻ so sánh trong suốt phủ lên nửa phải kén. Để cú chạm đi qua cho tới khi thẻ hiện.
	_info.mouse_behavior_recursive = Control.MOUSE_BEHAVIOR_DISABLED
	# Kén nằm giữa màn, đổi hình xong mới nhường chỗ bên phải cho thẻ.
	_stage.position.x = (_info.get_combined_minimum_size().x + 30) / 2
	_tween = create_tween()
	_tween.tween_interval(HOLD)
	_cocoon.whiten(_tween, WHITEN)
	_tween.parallel().tween_property(_cocoon, "scale", _cocoon.scale * 0.9, WHITEN).set_trans(Tween.TRANS_SINE)
	_tween.tween_callback(_change)
	_tween.tween_interval(ADMIRE)
	_tween.tween_property(_stage, "position:x", 0.0, 0.35).set_trans(Tween.TRANS_CUBIC).set_ease(Tween.EASE_OUT)
	_tween.parallel().tween_property(_info, "modulate:a", 1.0, 0.35)
	_tween.finished.connect(_settle)


## Kén đang che kín thì thay hình, rồi vỡ. Chỉ một lần dù người chơi tua.
func _change() -> void:
	if _changed:
		return
	_changed = true
	_scene.change(_after, _after.form)
	_cocoon.burst()
	AudioManager.play(AudioManager.Cue.EVOLVE)
	AudioManager.play_dragon(_after.species_id, _after.age)
	_scene.model.play(&"evolve_pose")
	if not Settings.reduced_motion:
		_scene.model.scale = Vector3.ONE * 0.85
		_scene.model.create_tween().tween_property(_scene.model, "scale", Vector3.ONE, 0.4).set_trans(Tween.TRANS_BACK).set_ease(Tween.EASE_OUT)


func _settle() -> void:
	_change()
	_skip.hide()
	_stage.position.x = 0.0
	_info.modulate.a = 1.0
	_info.process_mode = Node.PROCESS_MODE_INHERIT
	_info.mouse_behavior_recursive = Control.MOUSE_BEHAVIOR_INHERITED


## Lùi lúc đang diễn cũng là tua.
func on_back() -> bool:
	if _tween == null or not _tween.is_running():
		return false
	_skip_ahead()
	return true


func _skip_ahead() -> void:
	_tween.kill()
	_settle()


func _on_tap(event: InputEvent) -> void:
	if event is InputEventMouseButton and event.is_released() and _tween != null and _tween.is_running():
		_skip_ahead()


func _show_profile() -> void:
	Router.open("dragon", {"id": _after.id, "tab": "evo"})
