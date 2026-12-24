extends TestCase

## Giữ nguyên vật liệu đã có khi Lò rèn đóng (ADR 0015).
func test_bag_does_not_offer_a_hidden_forge_recipe() -> void:
	var previous: IslandState = Session.state
	var state: IslandState = IslandCodec.decode_reply(FileAccess.get_file_as_bytes("res://tests/fixtures/battle_reply.bin"), 0).state
	Session.state = state
	state.account.hq_level = 5
	state.account.tutorial_done = true
	state.forge_enabled = false
	state.balances["gold"] = 350
	state.inventory = {"ITM_012": 4, "ITM_011": 2, "ITM_019": 1, "ITM_018": 1, "ITM_006": 10}
	var hidden: Catalog.Recipe = Catalog.p1().recipe("REC_012")
	check(not CraftRules.is_open(hidden, state), "forge is closed")
	equal(CraftRules.block(hidden, state), I18n.error_text("FEATURE_LOCKED"), "enough materials cannot unlock the forge")
	var bag := BagScreen.new()
	Session.add_child(bag)
	for id: String in ["ITM_019", "ITM_018"]:
		bag._pick(id)
		check(not _can_craft(bag), "no forge shortcut for " + id)
		equal(state.item_count(id), 1, "material retained")
	bag._pick("ITM_006")
	check(_can_craft(bag), "ordinary crafting is still available")
	bag.free()

	# Liên kết đến công thức cũ không được mở phần chi tiết của công thức đã ẩn.
	var craft := CraftScreen.new()
	craft.args = {"recipe": "REC_012"}
	Session.add_child(craft)
	var visible: Array[Catalog.Recipe] = CraftRules.ordered(state)
	check(visible.has(Catalog.p1().recipe(craft._picked)), "detail must also come from the visible list")
	# Mô phỏng hộp xác nhận còn mở từ bản lưu cũ.
	craft._picked = hidden.id
	craft._ask(hidden)
	check(craft._dialog != null, "stale confirmation is on screen")
	craft.render()
	check(craft._dialog == null, "do not keep a hidden recipe's confirmation")
	craft._pick("REC_001")
	equal(craft._picked, "REC_001", "a valid selection is preserved")
	craft.free()
	Session.state = previous


static func _can_craft(bag: BagScreen) -> bool:
	for node: Button in bag.body.find_children("*", "Button", true, false):
		if node.text == I18n.t("ui.bag.use_craft") and not node.disabled:
			return true
	return false
