extends TestCase

const GB: int = 1073741824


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
