extends TestCase
## Màn 1280 × 720 chừa 90 px cho tai thỏ, bật đồng thời chữ lớn và bản dịch dài.


func test_long_english_with_large_text_and_a_cutout() -> void:
	var locale: String = I18n.locale
	var stretch: float = I18n.stretch
	var scale: float = Settings.text_scale
	I18n.set_language("en")
	I18n.stretch = 0.4
	Settings.set_text_scale(1.3)
	var host: Control = Control.new()
	host.size = Vector2(1190, 720)
	Session.add_child(host)

	var tutorial: TutorialPanel = TutorialPanel.new()
	host.add_child(tutorial)
	tutorial.refresh(TutorialFlow.steps().front())
	check(tutorial._bubble.size.y <= host.size.y, "TUT_002 hides the start button")
	tutorial.refresh(TutorialFlow.steps().back())
	check(tutorial._bubble.get_combined_minimum_size().x <= host.size.x, "TUT_011 crosses the safe area")
	check(tutorial._bubble.size.y <= host.size.y, "TUT_011 hides the last button")
	host.size.x = 1150
	check(tutorial._bubble.get_combined_minimum_size().x <= host.size.x, "TUT_011 after resizing")

	var breed: BreedScreen = BreedScreen.new()
	for i: int in 2:
		var slot: Control = breed._parent(null, i, i == 0)
		host.add_child(slot)
		var found: bool = false
		for label: Label in slot.find_children("*", "Label", true, false):
			if label.text == I18n.t("ui.breed.pick"):
				found = true
				# Bề ngang thực của dòng nhắc trong ô hẹp hơn ở 1280 × 720.
				label.size.x = 178
				check(label.get_line_count() > 1, "parent %d cuts off the prompt" % i)
		check(found, "missing parent prompt")
	breed.free()
	host.free()
	Settings.set_text_scale(scale)
	I18n.stretch = stretch
	I18n.set_language(locale)
