extends TestCase
## Câu báo lỗi có nút mở đúng màn để gỡ (UX06 §2).


func test_a_refusal_points_to_one_place() -> void:
	equal(NextStep.screen("HATCH_SLOT_FULL", ""), "hatch")
	equal(NextStep.screen("HATCH_SLOT_FULL", "hatch"), "", "already there")
	equal(NextStep.screen("HATCH_SLOT_FULL", "layout_edit"), "", "unsaved work stays")
	equal(NextStep.screen("QUEUE_FULL", ""), "", "building, research and evolution all have a queue")
	var island: String = FileAccess.get_file_as_string("res://scripts/island_scene.gd")
	for code: String in NextStep.SCREENS:
		var target: String = NextStep.SCREENS[code]
		check(I18n.has_key("error." + code), "%s has words" % code)
		check(NextStep.TITLES.has(target) and I18n.has_key(NextStep.TITLES[target]), "%s has a caption" % target)
		check(island.contains('Router.register("%s"' % target), "%s is a screen" % target)


func test_the_button_acts_once_and_leaves_with_its_line() -> void:
	var locale: String = I18n.locale
	var scale: float = Settings.text_scale
	I18n.set_language("en")
	Settings.set_text_scale(1.5)
	var host: Control = Control.new()
	host.size = Vector2(1024, 720)
	Session.add_child(host)
	var notice: Notice = Notice.new()
	host.add_child(notice)
	var opened: Array[int] = [0]
	notice.offer(I18n.error_text("DRAGON_CAP_FULL"), I18n.t("ui.hud.main.dragons"), func() -> void: opened[0] += 1)
	check(notice._step.visible, "the button shows")
	check(notice.size.x <= host.size.x, "a long refusal and its button fit a 4:3 screen, got %d" % notice.size.x)
	check(notice._step.get_combined_minimum_size().y >= 64.0, "big enough to touch")
	equal(notice.mouse_filter, Control.MOUSE_FILTER_IGNORE, "the rest lets touches through")
	notice._step.pressed.emit()
	equal(opened[0], 1)
	check(not notice.visible, "gone after the tap")
	notice.say("+50")
	check(not notice._step.visible, "the next line has no button")
	check(notice.size.x < 300.0, "and uses its own width")
	host.free()
	Settings.set_text_scale(scale)
	I18n.set_language(locale)
