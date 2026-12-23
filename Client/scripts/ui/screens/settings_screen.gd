class_name SettingsScreen
extends GameWindow


func _init() -> void:
	super("ui.set.title")


func _render(_state: IslandState) -> void:
	UiKit.clear(body)
	var list: VBoxContainer = UiKit.column(14)
	list.add_child(_volume("ui.set.music", Settings.music_volume, func(value: float) -> void: Settings.music_volume = value))
	list.add_child(_volume("ui.set.sfx", Settings.sfx_volume, func(value: float) -> void: Settings.sfx_volume = value))
	var grid: GridContainer = GridContainer.new()
	grid.columns = 2
	grid.add_theme_constant_override("h_separation", 14)
	grid.add_theme_constant_override("v_separation", 14)
	list.add_child(grid)
	grid.add_child(_switch("ui.set.mute_all", Settings.mute_all, func() -> void: Settings.mute_all = not Settings.mute_all))
	grid.add_child(_switch("ui.set.vibration", Settings.vibration, func() -> void: Settings.vibration = not Settings.vibration))
	grid.add_child(_switch("ui.set.reduce_motion", Settings.reduced_motion, func() -> void: Settings.reduced_motion = not Settings.reduced_motion))
	var languages: HBoxContainer = UiKit.row()
	for locale: String in I18n.LOCALES:
		var choice: Button = UiKit.button(I18n.t("ui.set.lang." + locale), _set_language.bind(locale), "TabButton")
		choice.toggle_mode = true
		choice.set_pressed_no_signal(locale == I18n.locale)
		languages.add_child(choice)
	grid.add_child(_line("ui.set.lang", languages, 240))
	list.add_child(UiKit.label("%s %s" % [ProjectSettings.get_setting("application/config/name"), ProjectSettings.get_setting("application/config/version")], "SoftLabel"))
	body.add_child(UiKit.scroll(list))


static func _line(key: String, control: Control, caption_width: float = 360.0) -> Control:
	var line: HBoxContainer = UiKit.row(20)
	var caption: Label = UiKit.label(I18n.t(key), "HeadingLabel")
	caption.custom_minimum_size.x = caption_width
	line.add_child(caption)
	line.add_child(control)
	var card: PanelContainer = UiKit.panel("CardPanel", line)
	card.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	return card


func _volume(key: String, value: float, assign: Callable) -> Control:
	var slider: HSlider = HSlider.new()
	slider.max_value = 1.0
	slider.step = 0.05
	slider.value = value
	slider.custom_minimum_size = Vector2(420, 64)
	slider.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	slider.value_changed.connect(func(next: float) -> void:
		assign.call(next)
		Settings.changed.emit())
	slider.drag_ended.connect(func(_moved: bool) -> void: Settings.save())
	return _line(key, slider)


func _switch(key: String, on: bool, flip: Callable) -> Control:
	var toggle: Button = UiKit.button(I18n.t("ui.set.on" if on else "ui.set.off"), func() -> void:
		flip.call()
		Settings.save()
		render(), "TabButton")
	toggle.toggle_mode = true
	toggle.set_pressed_no_signal(on)
	toggle.accessibility_name = I18n.t(key)
	return _line(key, toggle, 240)


func _set_language(locale: String) -> void:
	I18n.set_language(locale)
	Settings.save()
	render()
