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
