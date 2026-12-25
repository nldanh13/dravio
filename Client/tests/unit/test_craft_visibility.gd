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


static func _with_materials(fang: Catalog.Recipe) -> IslandState:
	var state: IslandState = IslandCodec.decode_reply(FileAccess.get_file_as_bytes("res://tests/fixtures/battle_reply.bin"), 0).state
	state.account.hq_level = 5
	state.account.tutorial_done = true
	state.forge_enabled = false
	state.inventory.clear()
	state.balances["gold"] = 10000
	for id: String in fang.inputs:
		state.inventory[id] = fang.inputs[id] * 3
	return state


func test_recipe_detail_and_actions_stay_in_the_active_filter() -> void:
	var previous: IslandState = Session.state
	var fang: Catalog.Recipe = Catalog.p1().recipe("REC_002")
	var state: IslandState = _with_materials(fang)
	Session.state = state
	var spare := GearState.new()
	spare.id = "spare"
	spare.def_id = fang.gear
	state.gear.append(spare)
	var craft := CraftScreen.new()
	craft.args = {"recipe": fang.id}
	Session.add_child(craft)
	craft._set_filter("gear")
	equal(craft._picked, fang.id, "keep the selected gear")
	check(_has_action(craft, "ui.craft.wear"), "spare gear can be worn")
	craft._set_quantity(2)
	craft._set_filter("item")
	equal(craft._picked, "REC_001", "only the item recipe is visible")
	equal(craft._quantity, 1, "a new recipe starts at one")
	check(not _has_action(craft, "ui.craft.wear"), "item filter cannot equip the hidden gear")
	craft._set_filter("can")
	craft._pick(fang.id)
	check(_has_action(craft, "ui.craft.confirm"), "enough materials for the fang")
	craft._ask(fang)
	state.inventory.clear()
	state.balances["gold"] = 0
	craft.render()
	equal(craft._picked, "", "nothing craftable")
	check(craft._dialog == null, "no stale confirmation")
	check(not _has_action(craft, "ui.craft.wear"), "no wearable output in empty results")
	check(not _has_action(craft, "ui.craft.confirm"), "no recipe action in empty results")
	craft._set_filter("gear")
	check(not craft._picked.is_empty() and not Catalog.p1().recipe(craft._picked).gear.is_empty(), "select gear again")
	craft.free()
	Session.state = previous


func test_craft_dialog_rechecks_the_requested_batch_and_spare_after_sync() -> void:
	var previous: IslandState = Session.state
	var fang: Catalog.Recipe = Catalog.p1().recipe("REC_002")
	var state: IslandState = _with_materials(fang)
	Session.state = state
	var craft := CraftScreen.new()
	craft.args = {"recipe": fang.id}
	Session.add_child(craft)
	craft._set_filter("gear")
	craft._set_quantity(2)
	craft._ask(fang)
	craft.render()
	equal(craft._quantity, 2, "batch of two available")
	check(craft._dialog != null, "redraw keeps a valid confirmation")
	for id: String in fang.inputs:
		state.inventory[id] = fang.inputs[id]
	check(craft._make(fang, 2), "release after sync closes without sending an invalid batch")
	craft.render()
	equal(craft._picked, fang.id, "gear recipe still visible")
	equal(craft._quantity, 1, "only one fang affordable after sync")
	check(craft._dialog == null, "do not confirm a batch of two after the limit drops")
	craft._ask(fang)
	state.inventory.clear()
	craft.render()
	check(craft._dialog == null, "do not confirm one fang when materials run out")
	check(_has_action(craft, "ui.short.open") and not _has_action(craft, "ui.craft.confirm"), "offers where to find them instead")
	for node: Button in craft.body.find_children("*", "Button", true, false):
		if node.text == I18n.t("ui.short.open"):
			node.pressed.emit()
			break
	craft.render()
	check(craft._dialog != null, "the shortage list stays through a redraw")
	craft.close_dialog()

	var spare := GearState.new()
	spare.id = "spare"
	spare.def_id = fang.gear
	state.gear.append(spare)
	var def: Catalog.Gear = Catalog.p1().gear(fang.gear)
	craft._dress(spare.id, def)
	craft.render()
	check(craft._dialog != null, "wearing a spare needs no materials")
	spare.dragon_id = state.dragons[0].id
	craft.render()
	check(craft._dialog == null, "cannot wear gear already equipped after sync")
	spare.dragon_id = ""
	craft._dress(spare.id, def)
	state.gear.erase(spare)
	check(craft._equip(state.dragons[0], spare.id, def), "release before redraw handles a missing spare")
	craft.render()
	check(craft._dialog == null, "cannot wear gear removed during sync")
	craft.free()
	Session.state = previous


static func _has_action(craft: CraftScreen, key: String) -> bool:
	for node: Button in craft.body.find_children("*", "Button", true, false):
		if node.text == I18n.t(key) and node.is_visible_in_tree():
			return true
	return false


static func _can_craft(bag: BagScreen) -> bool:
	for node: Button in bag.body.find_children("*", "Button", true, false):
		if node.text == I18n.t("ui.bag.use_craft") and not node.disabled:
			return true
	return false
