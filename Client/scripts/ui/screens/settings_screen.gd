class_name SettingsScreen
extends GameWindow


func _init() -> void:
	super("ui.set.title")


func _render(_state: IslandState) -> void:
	UiKit.clear(body)
	var list: VBoxContainer = UiKit.column(14)
	list.add_child(_volume("ui.set.music", Settings.music_volume, func(value: float) -> void: Settings.music_volume = value))
	list.add_child(_volume("ui.set.sfx", Settings.sfx_volume, func(value: float) -> void: Settings.sfx_volume = value))
	var motion: Button = UiKit.button(I18n.t("ui.set.on" if Settings.reduced_motion else "ui.set.off"), _toggle_motion, "TabButton")
	motion.toggle_mode = true
	motion.set_pressed_no_signal(Settings.reduced_motion)
	list.add_child(_line("ui.set.reduce_motion", motion))
	var languages: HBoxContainer = UiKit.row()
	for locale: String in I18n.LOCALES:
		var choice: Button = UiKit.button(I18n.t("ui.set.lang." + locale), _set_language.bind(locale), "TabButton")
		choice.toggle_mode = true
		choice.set_pressed_no_signal(locale == I18n.locale)
		languages.add_child(choice)
	list.add_child(_line("ui.set.lang", languages))
	list.add_child(UiKit.label("%s %s" % [ProjectSettings.get_setting("application/config/name"), ProjectSettings.get_setting("application/config/version")], "SoftLabel"))
	body.add_child(UiKit.scroll(list))


static func _line(key: String, control: Control) -> Control:
	var line: HBoxContainer = UiKit.row(20)
	var caption: Label = UiKit.label(I18n.t(key), "HeadingLabel")
	caption.custom_minimum_size.x = 360
	line.add_child(caption)
	line.add_child(control)
	return UiKit.panel("CardPanel", line)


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


func _toggle_motion() -> void:
	Settings.reduced_motion = not Settings.reduced_motion
	Settings.save()
	render()


func _set_language(locale: String) -> void:
	I18n.set_language(locale)
	Settings.save()
	render()
