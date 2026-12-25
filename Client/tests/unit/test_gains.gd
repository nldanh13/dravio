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
	area.free()
