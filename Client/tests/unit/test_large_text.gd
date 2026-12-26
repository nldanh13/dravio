extends TestCase
## Màn 1280 × 720 chừa 90 px cho tai thỏ, bật đồng thời chữ lớn và bản dịch dài.


func test_short_paragraph_keeps_its_theme_size() -> void:
	var scale := Settings.text_scale
	for factor: float in Settings.TEXT_SCALES:
		Settings.set_text_scale(factor)
		for style: String in ["", "HeadingLabel", "TitleLabel", "SoftLabel", "ErrorLabel", "NumberLabel", "SmallLabel"]:
			var reference := UiKit.label("OK", style)
			var text := UiKit.paragraph("OK", style, 520)
			Session.add_child(reference)
			Session.add_child(text)
			equal(text.get_theme_font_size("font_size"), reference.get_theme_font_size("font_size"), "%s at %s" % [style, factor])
			text.free()
			reference.free()
	Settings.set_text_scale(scale)


func test_paragraph_restores_the_current_size_after_shrinking() -> void:
	var scale := Settings.text_scale
	Settings.set_text_scale(1.0)
	var heading := UiKit.paragraph("Enhancement", "HeadingLabel")
	var caption := UiKit.sized(UiKit.paragraph("Enhancement", "SoftLabel"), 16)
	Session.add_child(heading)
	Session.add_child(caption)
	for factor: float in [1.5, 1.0]:
		heading.size.x = 50
		caption.size.x = 50
		Settings.set_text_scale(factor)
		var full := ThemeDB.get_project_theme().get_font_size("font_size", "HeadingLabel")
		equal(heading.get_theme_font_size("font_size"), ceili(full * UiKit.SMALLEST_FIT), "rescale at the same narrow width")
		heading.size.x = 520
		caption.size.x = 520
		equal(heading.get_theme_font_size("font_size"), full, "restore the heading")
		equal(caption.get_theme_font_size("font_size"), Settings.scaled(16), "restore the custom size")
	heading.free()
	caption.free()
	Settings.set_text_scale(scale)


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


func test_notice_and_concept_tip_share_the_safe_area() -> void:
	var previous := SafeArea.simulated_left
	SafeArea.simulated_left = 90.0
	var host := Control.new()
	host.size = Vector2(1280, 720)
	Session.add_child(host)
	var notice := Notice.new()
	var gains := GainCards.new()
	var layer := IslandScene._alert_layer(notice, gains)
	host.add_child(layer)
	equal(layer.mouse_filter, Control.MOUSE_FILTER_IGNORE, "empty space passes touches through")
	equal(layer.get_rect(), Rect2(90, 0, 1190, 720), "cutout on the left")
	var reward := Reward.new()
	reward.id = "gold"
	reward.qty = 10
	for x: float in [5.0, 600.0, 1275.0]:
		gains.pop([reward], Vector2(x, 500))
		var bounds := gains.get_global_rect()
		check(bounds.position.x >= 90 + GainCards.EDGE and bounds.end.x <= 1280 - GainCards.EDGE, "gains stay within both edges at %d" % x)
		if x == 600.0:
			check(absf(bounds.get_center().x - x) < 1.0, "gain stays over the tap with a left cutout")
	var tip: ConceptTip = null
	for child: Node in layer.get_children():
		if child is ConceptTip:
			tip = child
	check(tip != null, "keep the concept explanation above screens")
	if tip != null:
		notice.say("+50")
		var bounds := notice.get_global_rect()
		check(bounds.position.x >= 90.0 and bounds.end.x <= 1280.0, "inside the safe width")
		check(absf(bounds.get_center().x - 685.0) < 1.0, "center over the usable width")
		var screen := SettingsScreen.new()
		screen.size = Vector2(1190, 720)
		host.add_child(screen)
		tip._screen = screen
		tip._show("level")
		check(tip.visible and is_equal_approx(tip.global_position.x, screen.title_room().position.x), "the explanation starts at the title bar")
	host.free()
	SafeArea.simulated_left = previous


func test_hatch_notice_wraps_within_safe_area_and_shrinks_for_next_message() -> void:
	var locale := I18n.locale
	var stretch := I18n.stretch
	var scale := Settings.text_scale
	I18n.set_language("en")
	I18n.stretch = 0.4
	Settings.set_text_scale(1.5)
	var host := Control.new()
	host.size = Vector2(1190, 720)
	Session.add_child(host)
	var notice := Notice.new()
	host.add_child(notice)
	var hatch := I18n.t("ui.hatch.waiting")
	notice.say(hatch)
	notice.add("+50")
	for width: float in [1190.0, 1050.0]:
		host.size.x = width
		check(notice.size.x <= width, "hatch notice fits %d" % width)
		check(notice._label.autowrap_mode != TextServer.AUTOWRAP_OFF, "wrap instead of cutting off text")
		equal(notice._label.text, hatch, "keep the first line until timeout")
	notice._next()
	equal(notice._label.text, "+50", "deliver the next notice")
	check(notice.size.x < 300.0, "short notice uses its own width")
	host.free()
	Settings.set_text_scale(scale)
	I18n.stretch = stretch
	I18n.set_language(locale)


func test_hatch_reveal_actions_fit_after_a_safe_area_change() -> void:
	var locale := I18n.locale
	var stretch := I18n.stretch
	var scale := Settings.text_scale
	I18n.set_language("en")
	I18n.stretch = 0.4
	Settings.set_text_scale(1.5)
	var host := Control.new()
	host.size = Vector2(1440, 720)
	Session.add_child(host)
	var receipt := CommandReceipt.new()
	receipt.new_dragon = IslandCodec.decode_reply(FileAccess.get_file_as_bytes("res://tests/fixtures/battle_reply.bin"), 0).state.dragons[0]
	receipt.new_dragon.species_id = "DRG_008"
	receipt.new_dragon.age = DragonState.Age.BABY
	receipt.new_dragon.rarity = "Mythic"
	receipt.codex_first = true
	var before := Node.get_orphan_node_ids().size()
	var reveal := HatchReveal.new(receipt)
	host.add_child(reveal)
	var row: Control = reveal._info.get_parent()
	var wide := row.get_combined_minimum_size()
	# Cửa sổ 1280 × 720 trừ 90 px cho tai thỏ.
	host.size.x = 1190
	var need := row.get_combined_minimum_size()
	check(need.x <= host.size.x and need.y <= host.size.y, "both hatch buttons must fit the safe area")
	equal(reveal._info.find_children("*", "Button", true, false).size(), 2, "keep both actions")
	host.size.x = 1440
	equal(row.get_combined_minimum_size(), wide, "restore the original layout")
	reveal.free()
	equal(Node.get_orphan_node_ids().size(), before, "closing a Mythic reveal releases its title")
	host.free()
	Settings.set_text_scale(scale)
	I18n.stretch = stretch
	I18n.set_language(locale)


func test_long_parent_names_leave_the_hatch_actions_on_screen() -> void:
	var previous := Session.state
	var scale := Settings.text_scale
	Settings.set_text_scale(1.5)
	Session.state = IslandCodec.decode_reply(FileAccess.get_file_as_bytes("res://tests/fixtures/battle_reply.bin"), 0).state
	var receipt := CommandReceipt.new()
	receipt.new_dragon = Session.state.dragons[0]
	receipt.new_dragon.rarity = "Mythic"
	receipt.codex_first = true
	for id: String in ["one", "two"]:
		var parent := DragonState.new()
		parent.id = id
		parent.nickname = "W".repeat(16)
		Session.state.dragons.append(parent)
		receipt.new_dragon.parent_ids.append(id)
	var host := Control.new()
	host.size = Vector2(1190, 720)
	Session.add_child(host)
	var reveal := HatchReveal.new(receipt)
	host.add_child(reveal)
	var card: PanelContainer = reveal._info.find_children("*", "PanelContainer", true, false)[0]
	# Chiều cao đo được sau khi tên cả hai bố mẹ xuống dòng ở cỡ chữ 150%.
	card.custom_minimum_size.y = 688
	check(reveal._info.get_combined_minimum_size().y <= host.size.y, "long parent names must leave room for both actions")
	var scroll := card.get_parent() as ScrollContainer
	check(scroll != null and scroll.vertical_scroll_mode == ScrollContainer.SCROLL_MODE_AUTO, "the full family details remain reachable")
	host.free()
	Session.state = previous
	Settings.set_text_scale(scale)


func test_reward_amount_fits_below_the_icon_at_every_text_size() -> void:
	var scale := Settings.text_scale
	var reward := Reward.new()
	reward.id = "gold"
	for text_size: float in Settings.TEXT_SCALES:
		Settings.set_text_scale(text_size)
		for value: int in [2, 1200, 9999, 550000]:
			reward.qty = value
			var tile := UiKit.reward_tile(reward)
			Session.add_child(tile)
			tile.reset_size()
			var icon: Control = tile.get_child(0)
			var amount: Label = tile.get_child(1)
			var bounds := amount.get_rect()
			var context := "%s at %s" % [value, text_size]
			check(bounds.end.x <= tile.size.x and bounds.end.y <= tile.size.y, "amount stays inside " + context)
			check(bounds.position.y >= icon.get_rect().end.y, "keep the icon clear " + context)
			equal(amount.text, I18n.compact(value), "quantity " + context)
			tile.free()
	Settings.set_text_scale(scale)


func test_stage_map_keeps_all_touch_targets_apart_in_any_window() -> void:
	var state := IslandCodec.decode_reply(FileAccess.get_file_as_bytes("res://tests/fixtures/battle_reply.bin"), 0).state
	var map := StageMap.new(state, PveRules.next_stage(state))
	Session.add_child(map)
	equal(StageMap.SPOTS.size(), PveCatalog.p1().stages.size(), "one plate per stage")
	for room: Vector2 in [Vector2(1190, 590), Vector2(1500, 590), Vector2(1190, 830), Vector2(600, 400)]:
		map.fit(room)
		check(map.size.x >= room.x and map.size.y >= room.y, "the picture covers the window at " + str(room))
		var bounds := Rect2(Vector2.ZERO, map.size)
		var taken: Array[Rect2] = []
		for stage: StageNode in map.get_children():
			var button := stage.get_rect()
			check(bounds.encloses(button), stage.name + " clipped at " + str(room))
			check(minf(button.size.x, button.size.y) >= 64.0, "keep the touch area")
			check(not taken.any(func(other: Rect2) -> bool: return button.intersects(other)), stage.name + " overlaps at " + str(room))
			taken.append(button)
	var misses: Array[int] = [0]
	map.missed.connect(func() -> void: misses[0] += 1)
	for at: Vector2 in [map.spot(0), Vector2(map.size.x * 0.4, map.size.y * 0.7)]:
		for down: bool in [true, false]:
			var press := InputEventMouseButton.new()
			press.button_index = MOUSE_BUTTON_LEFT
			press.pressed = down
			press.global_position = at
			map._gui_input(press)
	equal(misses[0], 1, "only a tap on the sea hides the card")
	map.free()


func test_island_shortage_keeps_the_close_button_on_screen() -> void:
	var previous := Session.state
	var locale := I18n.locale
	var stretch := I18n.stretch
	var scale := Settings.text_scale
	var state := IslandCodec.decode_reply(FileAccess.get_file_as_bytes("res://tests/fixtures/battle_reply.bin"), 0).state
	state.account.tutorial_done = true
	state.balances = {}
	Session.state = state
	var hq := state.building_of_type(IslandState.HQ)
	equal(BuildRules.upgrade_error(hq, state), "INSUFFICIENT")
	var host := Control.new()
	host.size = Vector2(1190, 720)
	Session.add_child(host)
	Settings.set_text_scale(1.5)
	for lang: String in ["vi", "en"]:
		I18n.set_language(lang)
		for extra: float in [0.0, 0.4]:
			I18n.stretch = extra
			for level: int in [4, 24]:
				hq.level = level
				state.account.hq_level = level
				_check_upgrade_card(host, hq)
	host.free()
	Session.state = previous
	Settings.set_text_scale(scale)
	I18n.stretch = stretch
	I18n.set_language(locale)


func _check_upgrade_card(host: Control, hq: BuildingState) -> void:
	var card := BottomCard.new()
	host.add_child(card)
	card.show_building(hq.id)
	var width := card.get_combined_minimum_size().x
	check(width <= host.size.x, "%s +%s HQ%d needs %d px" % [I18n.locale, I18n.stretch, hq.level, width])
	var prompt := I18n.t("ui.short.open")
	check(card.find_children("*", "Button", true, false).any(func(b: Button) -> bool: return b.text == prompt and not b.disabled), "keep the shortage action")
	var next := Catalog.p1().building(hq.type_id).level(hq.level + 1)
	var shown: PackedStringArray = []
	for label: Label in card.find_children("*", "Label", true, false):
		shown.append(label.text)
	for id: String in next.cost:
		check(shown.has(I18n.number(next.cost[id])), "keep full price for " + id)
	var duration := ResearchRules.build_seconds(next.seconds, Session.state)
	check(shown.has(I18n.t("ui.bld.time", {"t": I18n.countdown(duration)})), "keep upgrade time")
	card.free()


func test_first_upgrade_leaves_room_to_drag_the_island() -> void:
	var previous := Session.state
	var locale := I18n.locale
	var stretch := I18n.stretch
	var scale := Settings.text_scale
	var state := IslandCodec.decode_reply(FileAccess.get_file_as_bytes("res://tests/fixtures/battle_reply.bin"), 0).state
	state.account.tutorial_done = true
	var hq := state.building_of_type(IslandState.HQ)
	hq.level = 1
	state.account.hq_level = 1
	state.balances = Catalog.p1().building(hq.type_id).level(2).cost.duplicate()
	Session.state = state
	equal(BuildRules.upgrade_error(hq, state), "")
	I18n.set_language("en")
	I18n.stretch = 0.4
	Settings.set_text_scale(1.5)
	var host := Control.new()
	host.size = Vector2(1190, 720)
	Session.add_child(host)
	var card := BottomCard.new()
	host.add_child(card)
	card.show_building(hq.id)
	# Khi còn chỗ, giá ngắn và thời gian cùng nằm một hàng để thẻ không che đảo.
	var price: HFlowContainer = card.find_children("*", "HFlowContainer", true, false).front()
	price.size.x = price.get_parent_control().get_combined_minimum_size().x
	price.notification(Container.NOTIFICATION_SORT_CHILDREN)
	equal(price.get_line_count(), 1, "first upgrade fits one line")
	check(card.get_combined_minimum_size().x <= host.size.x, "first upgrade fits the safe area")
	host.free()
	Session.state = previous
	Settings.set_text_scale(scale)
	I18n.stretch = stretch
	I18n.set_language(locale)


func test_four_resource_shortage_can_scroll_at_normal_text_size() -> void:
	var previous := Session.state
	var scale := Settings.text_scale
	var state := IslandCodec.decode_reply(FileAccess.get_file_as_bytes("res://tests/fixtures/battle_reply.bin"), 0).state
	state.balances = {}
	state.land_step = 1
	var step := LandRules.next(state)
	state.account.hq_level = step.hq
	Session.state = state
	Settings.set_text_scale(1.0)
	var screen := ShortageScreen.new()
	screen.args = {"cost": step.cost}
	Session.add_child(screen)
	equal(ShortageRules.gaps(step.cost, state, Session.server_now()).size(), 4, "keep all four resources")
	equal(screen._fit.vertical_scroll_mode, ScrollContainer.SCROLL_MODE_AUTO, "allow scrolling when the last source falls below the screen")
	check(screen._fit.clip_contents, "keep the sources inside the panel")
	check(screen._fit.custom_minimum_size.y <= screen.get_viewport_rect().size.y * FitScroll.DIALOG + 1, "limit panel height")
	screen.free()
	Session.state = previous
	Settings.set_text_scale(scale)


func test_leader_profile_keeps_close_button_on_screen() -> void:
	var previous: IslandState = Session.state
	var locale: String = I18n.locale
	var stretch: float = I18n.stretch
	var scale: float = Settings.text_scale
	Session.state = IslandCodec.decode_reply(FileAccess.get_file_as_bytes("res://tests/fixtures/battle_reply.bin"), 0).state
	Session.state.account.uid = "0123456789abcdef".repeat(2)
	var friend := Session.state.dragon(RosterRules.representative(Session.state))
	var host := Control.new()
	host.size = Vector2(1280, 720)
	Session.add_child(host)
	for lang: String in ["vi", "en"]:
		I18n.set_language(lang)
		for size: float in [1.3, 1.5]:
			Settings.set_text_scale(size)
			for long_name: bool in [true, false]:
				# Tách riêng tên rộng nhất và bản dịch dài để bắt cả hai nguyên nhân.
				friend.nickname = "W".repeat(16) if long_name else ""
				I18n.stretch = 0.0 if long_name else 0.4
				var screen := LeaderScreen.new()
				host.add_child(screen)
				var width := screen._window.get_combined_minimum_size().x
				check(width <= host.size.x * 0.88, "%s x%s nickname=%s needs %d px" % [lang, size, long_name, width])
				var expected := I18n.t("ui.leader.uid", {"id": "01234567…cdef"})
				var readable := false
				for label: Label in screen.find_children("*", "Label", true, false):
					if label.text == expected:
						# Còn 420 px cạnh nút sao chép khi chừa 90 px cho tai thỏ.
						label.size.x = 420
						var font := label.get_theme_font("font")
						var natural := font.get_string_size(expected, HORIZONTAL_ALIGNMENT_LEFT, -1, label.get_theme_font_size("font_size"))
						readable = natural.x <= 420 or label.get_line_count() > 1
				check(readable, "%s x%s keeps the end of the player ID" % [lang, size])
				screen.free()
	host.free()
	Session.state = previous
	Settings.set_text_scale(scale)
	I18n.stretch = stretch
	I18n.set_language(locale)


func test_journey_goal_wraps_in_todo_list() -> void:
	var locale: String = I18n.locale
	var stretch: float = I18n.stretch
	var scale: float = Settings.text_scale
	var state := IslandCodec.decode_reply(FileAccess.get_file_as_bytes("res://tests/fixtures/battle_reply.bin"), 0).state
	state.account.tutorial_done = true
	state.account.tutorial_flags.clear()
	# Bước 5 có mục tiêu dài ngay cả khi không kéo giãn bản dịch.
	for step: Catalog.JourneyStep in Catalog.p1().journey:
		if step.number == 5:
			break
		state.account.tutorial_flags[step.event] = true
	var screen := QuestScreen.new()
	var item := TodoRules.Item.new(TodoRules.Kind.JOURNEY, 1)
	Settings.set_text_scale(1.5)
	I18n.stretch = 0.0
	for lang: String in ["vi", "en"]:
		I18n.set_language(lang)
		var row := screen._todo_row(item, state, true)
		Session.add_child(row)
		var wrapped := false
		for label: Label in row.find_children("*", "Label", true, false):
			if label.text == JourneyRules.title(JourneyRules.current(state)):
				label.size.x = 652
				wrapped = label.get_line_count() > 1
		check(wrapped, "%s cuts off the journey goal" % lang)
		row.free()
	screen.free()
	Settings.set_text_scale(scale)
	I18n.stretch = stretch
	I18n.set_language(locale)


func test_dragon_profile_keeps_the_work_button_and_skill_close_button_visible() -> void:
	var previous := Session.state
	var locale := I18n.locale
	var stretch := I18n.stretch
	var scale := Settings.text_scale
	Session.state = IslandCodec.decode_reply(FileAccess.get_file_as_bytes("res://tests/fixtures/battle_reply.bin"), 0).state
	Session.state.quests.daily[DragonScreen.VISIT] = 1
	Session.state.account.tutorial_done = true
	var dragon := Session.state.dragons[0]
	dragon.task = null
	dragon.evolving = false
	var host := Control.new()
	host.size = Vector2(1280, 720)
	Session.add_child(host)
	I18n.stretch = 0.4
	for lang: String in ["vi", "en"]:
		I18n.set_language(lang)
		for size: float in [1.3, 1.5]:
			Settings.set_text_scale(size)
			var screen := DragonScreen.new()
			screen.args = {"id": dragon.id}
			host.add_child(screen)
			# Nút nói luôn việc cần làm thay cho dòng "Đang rảnh" bên cạnh.
			var offers := screen.find_children("*", "Button", true, false).filter(func(button: Button) -> bool: return button.text == I18n.t("ui.work.assign_job"))
			equal(offers.size(), 1, "%s x%s offers work to a free dragon" % [lang, size])
			screen.select_tab("skills")
			var width := screen._window.get_combined_minimum_size().x
			check(width <= host.size.x * 0.88, "%s x%s skill window needs %d px" % [lang, size, width])
			screen.free()
	host.free()
	Session.state = previous
	Settings.set_text_scale(scale)
	I18n.stretch = stretch
	I18n.set_language(locale)


func test_hungry_dragon_card_fits_the_safe_area() -> void:
	var previous := Session.state
	var locale := I18n.locale
	var stretch := I18n.stretch
	var scale := Settings.text_scale
	Session.state = IslandCodec.decode_reply(FileAccess.get_file_as_bytes("res://tests/fixtures/battle_reply.bin"), 0).state
	Session.state.account.tutorial_done = true
	var dragon := Session.state.dragons[0]
	dragon.satiety = 5
	dragon.task = null
	dragon.evolving = false
	var host := Control.new()
	host.size = Vector2(1190, 720)
	Session.add_child(host)
	I18n.stretch = 0.4
	Settings.set_text_scale(1.5)
	for lang: String in ["vi", "en"]:
		I18n.set_language(lang)
		for age: int in 3:
			dragon.age = age as DragonState.Age
			var card := BottomCard.new()
			host.add_child(card)
			card.show_dragon(dragon.id)
			var width := card.get_combined_minimum_size().x
			check(width <= host.size.x, "%s age %d hungry card needs %d px" % [lang, age, width])
			var details := BottomCard.dragon_line(dragon)
			var labels := card.find_children("*", "Label", true, false)
			check(labels.any(func(label: Label) -> bool: return label.text == details), "keep level, age, element and rarity")
			card.free()
	host.free()
	Session.state = previous
	Settings.set_text_scale(scale)
	I18n.stretch = stretch
	I18n.set_language(locale)


## Hộp thoại dài hơn màn thì cuộn ở mọi cỡ chữ; hộp vừa màn thì giữ nguyên chiều cao, không có thanh cuộn.
func test_a_tall_dialog_scrolls_at_every_text_size() -> void:
	var scale: float = Settings.text_scale
	var view: float = Session.get_viewport().get_visible_rect().size.y
	for factor: float in Settings.TEXT_SCALES:
		Settings.set_text_scale(factor)
		for tall: float in [view * 0.4, view * 1.2] as Array[float]:
			var content: VBoxContainer = VBoxContainer.new()
			content.custom_minimum_size.y = tall
			var fit: FitScroll = FitScroll.new(content, FitScroll.DIALOG)
			var panel: PanelContainer = UiKit.panel("WindowPanel", fit)
			Session.add_child(panel)
			fit.refresh()
			var height: float = panel.get_combined_minimum_size().y
			check(height <= view, "%d px of content at %s is %d px tall" % [tall, factor, height])
			equal(fit.get_v_scroll_bar().max_value > 0.0 and fit.vertical_scroll_mode == ScrollContainer.SCROLL_MODE_AUTO, tall > view or Settings.is_large_text(), "scrolls at %s with %d px" % [factor, tall])
			panel.free()
	Settings.set_text_scale(scale)
