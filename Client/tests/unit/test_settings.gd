extends TestCase

const GB: int = 1073741824


func test_the_first_run_follows_the_device() -> void:
	var language: String = I18n.locale
	var calm: bool = Settings.reduced_motion
	var contrast: bool = Settings.high_contrast
	Settings.follow_device("vi", true, false)
	equal(I18n.locale, "vi")
	check(Settings.reduced_motion, "the device asks for less motion")
	Settings.follow_device("fr", false, false)
	equal(I18n.locale, "en", "a language the game lacks")
	check(not Settings.reduced_motion and not Settings.high_contrast, "nothing asked")
	I18n.set_language(language)
	Settings.reduced_motion = calm
	Settings.set_high_contrast(contrast)


func test_auto_quality_follows_the_memory() -> void:
	equal(PaceKeeper.level("auto", int(2.8 * GB)), "low")
	equal(PaceKeeper.level("auto", int(3.6 * GB)), "medium")
	equal(PaceKeeper.level("auto", int(5.5 * GB)), "medium")
	equal(PaceKeeper.level("auto", int(7.4 * GB)), "high")
	equal(PaceKeeper.level("auto", 0), "medium", "unknown memory")
	equal(PaceKeeper.level("low", 16 * GB), "low", "the player's choice wins")


func test_resolution_drops_one_step_and_comes_back_slowly() -> void:
	equal(PaceKeeper.next_step(0, 0.5, 0, 6), 1, "one step at a time however slow it is")
	equal(PaceKeeper.next_step(3, 0.5, 0, 6), 3, "never below 75%")
	equal(PaceKeeper.next_step(2, 0.9, 0, 6), 2, "good enough stays")
	equal(PaceKeeper.next_step(2, 1.0, 5, 6), 2, "not yet")
	equal(PaceKeeper.next_step(2, 1.0, 6, 6), 1)


func _slow_window(pace: PaceKeeper) -> void:
	pace._since = Time.get_ticks_msec() - int(PaceKeeper.WINDOW * 1000)
	pace._frames = Engine.get_frames_drawn()
	pace._measure()


func test_background_frames_do_not_lower_resolution() -> void:
	var quality := Settings.quality
	var automatic := Settings.auto_performance
	var limit := Engine.max_fps
	Settings.quality = PaceKeeper.HIGH
	Settings.auto_performance = true
	var view := SubViewport.new()
	Session.add_child(view)
	var sun := DirectionalLight3D.new()
	view.add_child(sun)
	var pace := PaceKeeper.new(sun)
	view.add_child(pace)

	# Thông báo lấy lại tiêu điểm và chạy tiếp có thể đến theo cả hai thứ tự.
	for event: int in [Node.NOTIFICATION_APPLICATION_FOCUS_OUT, Node.NOTIFICATION_APPLICATION_PAUSED,
			Node.NOTIFICATION_APPLICATION_FOCUS_IN, Node.NOTIFICATION_APPLICATION_FOCUS_OUT,
			Node.NOTIFICATION_APPLICATION_RESUMED]:
		pace.notification(event)
		_slow_window(pace)
		equal(pace._step, 0, "ignore background window after %d" % event)
	pace.notification(Node.NOTIFICATION_APPLICATION_FOCUS_IN)
	_slow_window(pace)
	equal(pace._step, 1, "a slow foreground window still lowers resolution")
	pace.notification(Node.NOTIFICATION_APPLICATION_PAUSED)
	_slow_window(pace)
	pace.notification(Node.NOTIFICATION_APPLICATION_RESUMED)
	equal(pace._step, 1, "keep the previous level after a pause without focus events")
	check(pace._easing != null, "foreground scaling was scheduled")
	if pace._easing != null:
		pace._easing.custom_step(1.0)
	check(is_equal_approx(view.scaling_3d_scale, 0.9), "only the foreground window counted")

	Settings.quality = quality
	Settings.auto_performance = automatic
	pace._apply()
	view.free()
	Engine.max_fps = limit


func test_settings_override_a_resolution_change_in_progress() -> void:
	var quality := Settings.quality
	var automatic := Settings.auto_performance
	var limit := Engine.max_fps
	var view := SubViewport.new()
	Session.add_child(view)
	var sun := DirectionalLight3D.new()
	view.add_child(sun)
	var pace := PaceKeeper.new(sun)
	view.add_child(pace)
	var expected: Dictionary[String, float] = {"manual": 1.0, "low": 0.75, "unchanged": 0.9}
	for choice: String in expected:
		Settings.quality = PaceKeeper.HIGH
		Settings.auto_performance = true
		pace._apply()
		# Giả lập một lượt đo chậm rồi đổi cài đặt giữa lúc hình đang về 90%.
		_slow_window(pace)
		var transition := pace._easing
		if transition == null:
			check(false, "a slow measurement starts scaling")
			continue
		transition.custom_step(0.2)
		check(view.scaling_3d_scale < 1.0 and view.scaling_3d_scale > 0.9, "scaling in progress")
		Settings.auto_performance = choice != "manual"
		Settings.quality = PaceKeeper.LOW if choice == "low" else PaceKeeper.HIGH
		pace._apply()
		if transition.is_valid():
			transition.custom_step(1.0)
		check(is_equal_approx(view.scaling_3d_scale, expected[choice]), choice + " keeps the requested scale")
	Settings.quality = quality
	Settings.auto_performance = automatic
	pace._apply()
	view.free()
	Engine.max_fps = limit


func test_full_screen_menus_cap_frames_without_resetting_the_island() -> void:
	# Router xếp âm mở và đóng màn để phát ở cuối khung, sau khi bài đo FPS đã xong.
	var cues := AudioManager._wanted.duplicate()
	var old_host := Router._host
	var factories := Router._factories.duplicate()
	var limit := Engine.max_fps
	var fps := Settings.fps
	var saver := Settings.battery_saver
	Settings.fps = 60
	Settings.battery_saver = false
	var view := SubViewport.new()
	Session.add_child(view)
	var host := Control.new()
	view.add_child(host)
	Router.setup(host)
	Router.register("pace_menu", SettingsScreen.new)
	Router.register("pace_detail", SettingsScreen.new)
	Router.register("pace_popup", Control.new)
	var sun := DirectionalLight3D.new()
	view.add_child(sun)
	var pace := PaceKeeper.new(sun)
	view.add_child(pace)

	equal(Engine.max_fps, 60, "island")
	view.scaling_3d_scale = 0.85
	Router.open("pace_menu")
	equal(Engine.max_fps, 30, "full screen menu")
	equal(PaceKeeper.frames_per_second(), 60, "settings still shows the island rate")
	Router.open("pace_detail")
	Router.back()
	equal(Engine.max_fps, 30, "another full screen menu is still open")
	Router.clear()
	equal(Engine.max_fps, 60, "return to island")
	check(is_equal_approx(view.scaling_3d_scale, 0.85), "opening a menu preserves adaptive resolution")
	Router.open("pace_popup")
	equal(Engine.max_fps, 60, "a popup leaves the island running")
	Router.clear()

	Router.open("pace_menu")
	Settings.fps = 30
	pace._apply()
	Settings.fps = 60
	pace._apply()
	equal(Engine.max_fps, 30, "changing the setting cannot lift the menu cap")
	Settings.battery_saver = true
	pace._apply()
	Router.back()
	equal(Engine.max_fps, 30, "return with battery saver on")

	Settings.fps = fps
	Settings.battery_saver = saver
	pace._apply()
	view.free()
	Engine.max_fps = limit
	Router._factories.assign(factories)
	Router.setup(old_host if is_instance_valid(old_host) else null)
	AudioManager._wanted.assign(cues)


func test_battery_saver_holds_thirty_frames() -> void:
	var before: Array = [Settings.fps, Settings.battery_saver]
	Settings.fps = 60
	Settings.battery_saver = true
	equal(PaceKeeper.frames_per_second(), 30)
	Settings.battery_saver = false
	equal(PaceKeeper.frames_per_second(), 60)
	Settings.fps = before[0]
	Settings.battery_saver = before[1]


func test_every_notice_has_its_text() -> void:
	var notices: Dictionary[String, String] = LicenseScreen.notices()
	check(notices.size() > 50, "the engine lists what it is built with")
	for name: String in notices:
		check(notices[name].length() > 80, "no text for " + name)
	check(notices["Nunito"].contains("SIL OPEN FONT LICENSE"), "the font licence is the real one")


func test_high_contrast_reaches_seven_and_goes_back() -> void:
	var theme: Theme = ThemeDB.get_project_theme()
	var soft: Color = theme.get_color("font_color", "SoftLabel")
	var card: StyleBox = theme.get_stylebox("panel", "CardPanel")
	var main: StyleBox = theme.get_stylebox("normal", "PrimaryButton")
	Settings.set_high_contrast(true)
	for type: String in ["SoftLabel", "ErrorLabel", "Label"]:
		var ink: Color = theme.get_color("font_color", type)
		check(Contrast.ratio(ink, Palette.RAISED) >= 7.0, "%s on a card is %.1f" % [type, Contrast.ratio(ink, Palette.RAISED)])
	for rarity: String in Palette.RARITY:
		check(Contrast.ratio(Contrast.ink(Palette.RARITY[rarity]), Palette.RAISED) >= 7.0, "%s is %.1f" % [rarity, Contrast.ratio(Contrast.ink(Palette.RARITY[rarity]), Palette.RAISED)])
	check(theme.get_stylebox("normal", "PrimaryButton") is StyleBoxFlat, "the main button gets an outline")
	Settings.set_high_contrast(false)
	equal(theme.get_color("font_color", "SoftLabel"), soft)
	check(theme.get_stylebox("panel", "CardPanel") == card, "the same card comes back")
	check(theme.get_stylebox("normal", "PrimaryButton") == main and not main is StyleBoxFlat, "so does the main button")
