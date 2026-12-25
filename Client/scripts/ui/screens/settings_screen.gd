class_name SettingsScreen
extends GameWindow
## Cài đặt trên máy này (S55): đổi là có hiệu lực ngay, không có nút Lưu.

const TABS: Array[String] = ["audio", "display", "access", "lang", "support"]

var _tab: String = "audio"


func _init() -> void:
	super("ui.set.title")


func _render(state: IslandState) -> void:
	UiKit.clear(body)
	var columns: HBoxContainer = UiKit.row(20)
	columns.size_flags_vertical = Control.SIZE_EXPAND_FILL
	body.add_child(columns)
	var tabs: VBoxContainer = UiKit.column()
	columns.add_child(UiKit.share(tabs, 22))
	for tab: String in TABS:
		tabs.add_child(UiKit.flexible(UiKit.tab(I18n.t("ui.set.tab." + tab), tab == _tab, select_tab.bind(tab), 0)))
	var list: VBoxContainer = UiKit.column(10)
	match _tab:
		"audio": _audio(list)
		"display": _display(list)
		"access": _access(list)
		"lang": list.add_child(_choice("ui.set.lang", I18n.LOCALES, I18n.locale, func(id: String) -> String: return I18n.t("ui.set.lang." + id), _set_language))
		_: _support(list, state)
	columns.add_child(UiKit.share(keep_scroll(_tab, list), 78))


func select_tab(tab: String) -> void:
	_tab = tab
	render()


func _audio(list: VBoxContainer) -> void:
	list.add_child(_volume("ui.set.music", Settings.music_volume, func(value: float) -> void: Settings.music_volume = value))
	list.add_child(_volume("ui.set.sfx", Settings.sfx_volume, func(value: float) -> void: Settings.sfx_volume = value, AudioManager.play.bind(AudioManager.Cue.HARVEST)))
	list.add_child(_volume("ui.set.voice", Settings.voice_volume, func(value: float) -> void: Settings.voice_volume = value, _dragon_call))
	list.add_child(_switch("ui.set.mute_all", Settings.mute_all, func() -> void: Settings.mute_all = not Settings.mute_all))


## Con rồng đại diện kêu thử một tiếng.
func _dragon_call() -> void:
	var dragon: DragonState = Session.state.dragon(RosterRules.representative(Session.state))
	if dragon != null:
		AudioManager.play_dragon(dragon.species_id, dragon.age)


func _display(list: VBoxContainer) -> void:
	var note: String = I18n.t("ui.set.quality.now", {"q": I18n.t("ui.set.quality." + PaceKeeper.level("auto", PaceKeeper.memory()))}) if Settings.quality == "auto" else ""
	if Settings.quality == PaceKeeper.HIGH and PaceKeeper.level("auto", PaceKeeper.memory()) != PaceKeeper.HIGH:
		note = I18n.t("ui.set.quality.warn")
	list.add_child(_choice("ui.set.quality", Settings.QUALITIES, Settings.quality, func(id: String) -> String: return I18n.t("ui.set.quality." + id),
		func(id: String) -> void: Settings.quality = id, note))
	list.add_child(_choice("ui.set.fps", ["30", "60"], str(PaceKeeper.frames_per_second()), func(id: String) -> String: return id,
		func(id: String) -> void: Settings.fps = id.to_int(), I18n.t("ui.set.fps.battery") if Settings.battery_saver else "", Settings.battery_saver))
	list.add_child(_switch("ui.set.battery", Settings.battery_saver, func() -> void: Settings.battery_saver = not Settings.battery_saver, "ui.set.battery.desc"))
	list.add_child(_switch("ui.set.auto_perf", Settings.auto_performance, func() -> void: Settings.auto_performance = not Settings.auto_performance, "ui.set.auto_perf.desc"))


func _access(list: VBoxContainer) -> void:
	var sizes: Array[String] = []
	for size: float in Settings.TEXT_SCALES:
		sizes.append(str(size))
	list.add_child(_choice("ui.set.text_scale", sizes, str(Settings.text_scale), func(id: String) -> String: return "%d%%" % roundi(id.to_float() * 100),
		func(id: String) -> void: Settings.set_text_scale(id.to_float()), I18n.t("ui.set.text_scale.sample")))
	list.add_child(_switch("ui.set.reduce_motion", Settings.reduced_motion, func() -> void: Settings.reduced_motion = not Settings.reduced_motion))
	list.add_child(_switch("ui.set.high_contrast", Settings.high_contrast, func() -> void: Settings.set_high_contrast(not Settings.high_contrast), "ui.set.high_contrast.desc"))
	list.add_child(_switch("ui.set.colorblind", Settings.colorblind, func() -> void: Settings.colorblind = not Settings.colorblind, "ui.set.colorblind.desc"))
	if Settings.colorblind:
		var bars: HBoxContainer = UiKit.row(16)
		for id: String in ["satiety", "energy", "health"]:
			bars.add_child(UiKit.stat_bar(id, 0.7, "70%"))
		list.add_child(bars)
	list.add_child(_switch("ui.set.vibration", Settings.vibration, func() -> void: Settings.vibration = not Settings.vibration))


func _support(list: VBoxContainer, state: IslandState) -> void:
	var copy: Button = UiKit.button(I18n.t("ui.set.copy"), Callable())
	copy.pressed.connect(func() -> void:
		DisplayServer.clipboard_set(state.account.uid)
		copy.text = I18n.t("ui.set.copied.short"))
	list.add_child(_line("ui.set.player_id", copy, state.account.uid))
	list.add_child(_line("ui.set.faq", UiKit.button(I18n.t("ui.btn.open"), Router.open.bind("faq")), I18n.t("ui.faq.note")))
	list.add_child(_line("ui.set.licenses", UiKit.button(I18n.t("ui.btn.view"), Router.open.bind("licenses"))))
	list.add_child(UiKit.label("%s %s" % [ProjectSettings.get_setting("application/config/name"), ProjectSettings.get_setting("application/config/version")], "SoftLabel", HORIZONTAL_ALIGNMENT_RIGHT))


## Tên và ghi chú bên trái, điều khiển bên phải.
static func _line(key: String, control: Control, note: String = "") -> PanelContainer:
	var line: HBoxContainer = UiKit.row(20)
	var words: VBoxContainer = UiKit.column(0)
	words.alignment = BoxContainer.ALIGNMENT_CENTER
	words.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	words.add_child(UiKit.trimmed(UiKit.label(I18n.t(key), "NumberLabel"), 150))
	if not note.is_empty():
		words.add_child(UiKit.paragraph(note, "SoftLabel", 200))
	line.add_child(words)
	control.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	line.add_child(control)
	return UiKit.panel("CardPanel", line)


## Tên ở trên, dưới là hàng lựa chọn rộng hết thẻ, rồi tới ghi chú.
func _choice(key: String, ids: Array[String], current: String, name_of: Callable, pick: Callable, note: String = "", locked: bool = false) -> PanelContainer:
	var column: VBoxContainer = UiKit.column(6)
	column.add_child(UiKit.label(I18n.t(key), "NumberLabel"))
	var line: HBoxContainer = UiKit.row()
	for id: String in ids:
		var tab: Button = UiKit.tab(str(name_of.call(id)), id == current, func() -> void:
			pick.call(id)
			Settings.save()
			render())
		tab.disabled = locked
		line.add_child(UiKit.flexible(tab, 100))
	column.add_child(line)
	if not note.is_empty():
		column.add_child(UiKit.paragraph(note, "SoftLabel"))
	return UiKit.panel("CardPanel", column)


## Thanh kéo với nút − và + ở hai đầu. [param sample] kêu thử một tiếng ở mức mới.
func _volume(key: String, value: float, assign: Callable, sample: Callable = Callable()) -> Control:
	var column: VBoxContainer = UiKit.column(0)
	var head: HBoxContainer = UiKit.row()
	head.add_child(UiKit.label(I18n.t(key), "NumberLabel"))
	var number: Label = UiKit.label("%d%%" % roundi(value * 100), "SoftLabel", HORIZONTAL_ALIGNMENT_RIGHT)
	number.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	head.add_child(number)
	column.add_child(head)
	var slider: HSlider = HSlider.new()
	slider.max_value = 1.0
	slider.step = 0.05
	slider.value = value
	slider.accessibility_name = I18n.t(key)
	slider.custom_minimum_size = Vector2(200, 64)
	slider.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	slider.value_changed.connect(func(next: float) -> void:
		number.text = "%d%%" % roundi(next * 100)
		assign.call(next)
		Settings.changed.emit())
	var keep: Callable = func(_moved: bool) -> void:
		Settings.save()
		if sample.is_valid():
			sample.call()
	slider.drag_ended.connect(keep)
	var line: HBoxContainer = UiKit.row(12)
	for step: float in [-0.1, 0.1] as Array[float]:
		var button: Button = UiKit.symbol_button("−" if step < 0 else "+", "ui.set.quieter" if step < 0 else "ui.set.louder", func() -> void:
			slider.value += step
			keep.call(true))
		line.add_child(button)
	line.add_child(slider)
	line.move_child(slider, 1)
	column.add_child(line)
	var card: PanelContainer = UiKit.panel("CardPanel", column)
	if Settings.mute_all:
		card.modulate = Color(1, 1, 1, 0.55)
	return card


func _switch(key: String, on: bool, flip: Callable, note_key: String = "") -> Control:
	return _line(key, ToggleSwitch.new(I18n.t(key), on, func() -> void:
		flip.call()
		Settings.save()
		render()), I18n.t(note_key) if not note_key.is_empty() else "")


func _set_language(locale: String) -> void:
	I18n.set_language(locale)
