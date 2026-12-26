extends TestCase
## Quà trong biên nhận thành thẻ, và lúc nào thì có bảng mừng trứng hiếm.


func _egg(species: String, rarity: String) -> EggState:
	var egg: EggState = EggState.new()
	egg.species_id = species
	egg.rarity = rarity
	return egg


func test_only_what_came_in_becomes_a_card() -> void:
	var receipt: CommandReceipt = CommandReceipt.new()
	receipt.balance_delta = {"gold": 200, "food": -50}
	receipt.item_delta = {"ITM_003": 2}
	receipt.new_eggs = [_egg("DRG_002", "Common")]
	var list: Array[Reward] = ReceiptText.gains(receipt)
	equal(list.map(func(reward: Reward) -> String: return "%s %d" % [reward.id, reward.qty]), ["gold 200", "ITM_003 2", "DRG_002 1"])
	equal(ReceiptText.gains(CommandReceipt.new()).size(), 0)


func test_the_window_is_for_epic_eggs_and_up() -> void:
	var receipt: CommandReceipt = CommandReceipt.new()
	equal(ReceiptText.rare_egg(receipt), null)
	receipt.new_eggs = [_egg("DRG_002", "Rare")]
	equal(ReceiptText.rare_egg(receipt), null)
	receipt.new_eggs = [_egg("DRG_002", "Epic"), _egg("DRG_008", "Mythic"), _egg("DRG_003", "Epic")]
	equal(ReceiptText.rare_egg(receipt).species_id, "DRG_008")


func test_many_gains_end_with_a_count() -> void:
	var list: Array[Reward] = []
	for i: int in 7:
		var reward: Reward = Reward.new()
		reward.id = "gold"
		reward.qty = 1
		list.append(reward)
	var cards: GainCards = GainCards.new()
	Session.add_child(cards)
	cards.pop(list, Vector2(5, 5))
	equal(cards.get_child_count(), GainCards.MOST)
	check(cards.position.x >= GainCards.EDGE and cards.position.y >= GainCards.EDGE, "stays on screen")
	cards.free()


func test_cards_step_aside_while_a_window_is_open() -> void:
	var list: Array[Reward] = []
	for id: String in ["gold", "food"]:
		var reward: Reward = Reward.new()
		reward.id = id
		reward.qty = 25
		list.append(reward)
	var area: SafeArea = SafeArea.new()
	area.size = Vector2(1280, 720)
	Session.add_child(area)
	var cards: GainCards = GainCards.new()
	area.add_child(cards)
	cards.pop(list, Vector2(640, 500))
	check(cards.vertical and cards.position.y > 300.0, "next to the finger on the island")
	cards.step_aside()
	check(not cards.vertical and is_equal_approx(cards.position.y, GainCards.top()), "above the banner that just opened")
	cards.pop(list, Vector2(640, 500), true)
	check(is_equal_approx(cards.position.y, GainCards.top()), "in the title bar")
	equal((cards.get_child(0).find_children("*", "Label", true, false)[0] as Label).text, "+25", "the picture names it in a row")
	cards.position.y = GainCards.IN_TITLE
	Router.emptied.emit()
	check(is_equal_approx(cards.position.y, GainCards.UNDER_HUD), "below the resource bar once the window closes")
	area.free()


func test_cards_and_the_notice_take_turns_at_the_top() -> void:
	var gold: Reward = Reward.new()
	gold.id = "gold"
	gold.qty = 50
	var notice: Notice = Notice.new()
	var cards: GainCards = GainCards.new()
	var layer: SafeArea = IslandScene._alert_layer(notice, cards)
	Session.add_child(layer)
	notice.add("done")
	cards.pop([gold], Vector2(640, 500), true)
	check(cards.visible and not notice.visible, "the cards go first")
	notice.add("later")
	check(not notice.visible, "a new line waits for the cards")
	cards.hide()
	check(notice.visible, "the interrupted line comes back")
	equal(notice._label.text, "done")
	notice._next()
	equal(notice._label.text, "later")
	cards.pop([gold], Vector2(640, 500), true)
	notice.say("now")
	check(notice.visible and not cards.visible, "an answer to a tap does not wait")
	equal(notice._label.text, "now")
	notice.offer("full", "open", func() -> void: pass)
	cards.pop([gold], Vector2(640, 500), true)
	check(notice.visible and not cards.visible, "a way out of an error is not covered")
	notice.say("beside")
	cards.pop([gold], Vector2(640, 500))
	check(notice.visible and cards.visible, "cards next to the finger do not disturb the line")
	layer.free()


func test_the_next_step_is_never_cut_off_on_the_island() -> void:
	var previous: IslandState = Session.state
	var state: IslandState = IslandCodec.decode_reply(FileAccess.get_file_as_bytes("res://tests/fixtures/battle_reply.bin"), 0).state
	Session.state = state
	var locale: String = I18n.locale
	var scale: float = Settings.text_scale
	for lang: String in ["vi", "en"]:
		I18n.set_language(lang)
		for size: float in [1.0, 1.15, 1.3, 1.5] as Array[float]:
			Settings.set_text_scale(size)
			var hud: Hud = Hud.new()
			hud.size = Vector2(1280, 720)
			Session.add_child(hud)
			hud._badge.show()
			var room: float = hud._goal.custom_minimum_size.x - 32 - 50 - 24 - hud._badge.get_combined_minimum_size().x
			var lines: PackedStringArray = Catalog.p1().journey.map(JourneyRules.goal)
			for kind: int in TodoRules.Kind.values():
				if kind != TodoRules.Kind.JOURNEY:
					lines.append(TodoRules.title(TodoRules.Item.new(kind as TodoRules.Kind, 12, state.building_of_type(IslandState.HQ).id), state))
			for text: String in lines:
				hud._goal_text.text = text
				hud._goal_text.size = Vector2(room, 0)
				check(hud._goal_text.get_line_count() <= 2, "%s at %d%%: %s" % [lang, roundi(size * 100), text])
				check(hud._goal_text.get_line_count() * hud._goal_text.get_line_height() <= hud._goal.size.y - 2, "%s at %d%% fits the button: %s" % [lang, roundi(size * 100), text])
			hud.free()
	Session.state = previous
	Settings.set_text_scale(scale)
	I18n.set_language(locale)
