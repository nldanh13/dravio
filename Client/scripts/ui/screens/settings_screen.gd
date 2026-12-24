class_name SettingsScreen
extends GameWindow


func _init() -> void:
	super("ui.set.title")


func _render(_state: IslandState) -> void:
	UiKit.clear(body)
	var columns: HBoxContainer = UiKit.row(20)
	var audio: VBoxContainer = _group(columns, "ui.set.tab.audio")
	audio.add_child(_volume("ui.set.music", Settings.music_volume, func(value: float) -> void: Settings.music_volume = value))
	audio.add_child(_volume("ui.set.sfx", Settings.sfx_volume, func(value: float) -> void: Settings.sfx_volume = value))
	audio.add_child(_switch("ui.set.mute_all", Settings.mute_all, func() -> void: Settings.mute_all = not Settings.mute_all))
	audio.add_child(_switch("ui.set.vibration", Settings.vibration, func() -> void: Settings.vibration = not Settings.vibration))
	var display: VBoxContainer = _group(columns, "ui.set.tab.display")
	var languages: HBoxContainer = UiKit.row()
	for locale: String in I18n.LOCALES:
		languages.add_child(UiKit.flexible(UiKit.tab(I18n.t("ui.set.lang." + locale), locale == I18n.locale, _set_language.bind(locale))))
	display.add_child(_stack("ui.set.lang", languages))
	var sizes: HBoxContainer = UiKit.row()
	for size: float in Settings.TEXT_SCALES:
		sizes.add_child(UiKit.flexible(UiKit.tab("%d%%" % roundi(size * 100), size == Settings.text_scale, _set_text_scale.bind(size)), 100))
	display.add_child(_stack("ui.set.text_scale", sizes))
	display.add_child(_switch("ui.set.reduce_motion", Settings.reduced_motion, func() -> void: Settings.reduced_motion = not Settings.reduced_motion))
	display.add_child(UiKit.label("%s %s" % [ProjectSettings.get_setting("application/config/name"), ProjectSettings.get_setting("application/config/version")], "SoftLabel", HORIZONTAL_ALIGNMENT_RIGHT))
	body.add_child(UiKit.scroll(columns))


static func _group(columns: HBoxContainer, key: String) -> VBoxContainer:
	var group: VBoxContainer = UiKit.column(8)
	group.add_child(UiKit.section(I18n.t(key)))
	columns.add_child(UiKit.share(group, 1))
	return group


## Tên ở trên, dưới là hàng lựa chọn rộng hết thẻ.
static func _stack(key: String, control: Control) -> PanelContainer:
	var column: VBoxContainer = UiKit.column(0)
	column.add_child(UiKit.label(I18n.t(key), "NumberLabel"))
	column.add_child(control)
	return UiKit.panel("CardPanel", column)


func _volume(key: String, value: float, assign: Callable) -> Control:
	var slider: HSlider = HSlider.new()
	slider.max_value = 1.0
	slider.step = 0.05
	slider.value = value
	slider.custom_minimum_size = Vector2(200, 64)
	slider.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	slider.value_changed.connect(func(next: float) -> void:
		assign.call(next)
		Settings.changed.emit())
	slider.drag_ended.connect(func(_moved: bool) -> void: Settings.save())
	return _stack(key, slider)


func _switch(key: String, on: bool, flip: Callable) -> Control:
	var line: HBoxContainer = UiKit.row(20)
	var caption: Label = UiKit.trimmed(UiKit.label(I18n.t(key), "NumberLabel"), 150)
	caption.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	line.add_child(caption)
	line.add_child(ToggleSwitch.new(I18n.t(key), on, func() -> void:
		flip.call()
		Settings.save()
		render()))
	return UiKit.panel("CardPanel", line)


func _set_text_scale(size: float) -> void:
	Settings.set_text_scale(size)
	Settings.save()


func _set_language(locale: String) -> void:
	I18n.set_language(locale)
	Settings.save()
	render()
