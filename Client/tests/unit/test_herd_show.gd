extends TestCase
## Con nào hiện trên đảo: tự xếp, tự chọn, trần theo máy.


func test_the_game_picks_until_the_player_does() -> void:
	var state: IslandState = _herd(5)
	state.account.representative_dragon_id = "D3"
	state.favorites = {"D4": true}
	state.dragons[2].age = DragonState.Age.BABY
	var none: HerdShow.Choice = HerdShow.Choice.new()
	equal(HerdShow.picked(state, none, 4), PackedStringArray(["D3", "D4", "D2", "D0"]), "representative, favorite, baby, then the rest")
	equal(HerdShow.picked(state, none, 40).size(), 5, "every dragon stands there once")


func test_hiding_one_does_not_pull_in_another() -> void:
	var state: IslandState = _herd(5)
	var choice: HerdShow.Choice = HerdShow.changed(state, HerdShow.Choice.new(), 3, "D1", false)
	equal(HerdShow.picked(state, choice, 3), PackedStringArray(["D0", "D2"]))
	choice = HerdShow.changed(state, choice, 3, "D4", true)
	equal(HerdShow.picked(state, choice, 3), PackedStringArray(["D0", "D2", "D4"]))
	choice = HerdShow.changed(state, choice, 3, "D3", true)
	equal(HerdShow.picked(state, choice, 3), PackedStringArray(["D0", "D2", "D4"]), "no room for a fourth")


func test_new_dragons_come_out_while_there_is_room() -> void:
	var state: IslandState = _herd(3)
	var choice: HerdShow.Choice = HerdShow.changed(state, HerdShow.Choice.new(), 3, "D0", false)
	state.dragons.append(_dragon("NEW"))
	equal(HerdShow.picked(state, choice, 3), PackedStringArray(["D1", "D2", "NEW"]))
	equal(HerdShow.picked(state, choice, 2), PackedStringArray(["D1", "D2"]), "a weaker phone keeps the chosen ones")
	state.dragons.remove_at(1)
	equal(HerdShow.picked(state, choice, 3), PackedStringArray(["D2", "NEW"]), "a released dragon frees its place, a hidden one stays hidden")


func test_an_empty_island_is_allowed_and_remembered() -> void:
	var before: String = HerdShow._path
	HerdShow._path = "user://test_herd_show.cfg"
	var state: IslandState = _herd(1)
	state.account.uid = "U_SHOW"
	HerdShow.toggle(state, "D0")
	HerdShow._choice = null
	equal(HerdShow.shown(state).size(), 0, "read back from the file")
	HerdShow.reset(state)
	equal(HerdShow.shown(state).size(), 1)
	DirAccess.remove_absolute(HerdShow._path)
	HerdShow._path = before
	HerdShow._choice = null


func test_last_hidden_dragon_can_be_shown_after_the_other_leaves() -> void:
	var state := IslandCodec.decode_reply(FileAccess.get_file_as_bytes("res://tests/fixtures/battle_reply.bin"), 0).state
	state.account.tutorial_done = true
	state.dragons.resize(2)
	var first := state.dragons[0]
	state.account.representative_dragon_id = first.id
	var previous := Session.state
	var uid := HerdShow._uid
	var choice := HerdShow._choice
	Session.state = state
	HerdShow._uid = state.account.uid
	HerdShow._choice = HerdShow.changed(state, HerdShow.Choice.new(), 2, first.id, false)
	state.preserved.append(state.dragons.pop_back())
	check(HerdShow.shown(state).is_empty(), "the hidden dragon stays hidden until the player chooses")

	var list := DragonListScreen.new()
	Session.add_child(list)
	check(_has_button(list, "ui.show.open"), "the island picker is still reachable")
	list.free()
	var profile := DragonScreen.new()
	profile.args = {"id": first.id}
	var more := VBoxContainer.new()
	profile._draw_more(more)
	check(_has_button(more, "ui.show.show_one"), "the hidden dragon can return from its profile")
	more.free()
	HerdShow._choice = HerdShow.changed(state, HerdShow._choice, 2, first.id, true)
	equal(HerdShow.shown(state), PackedStringArray([first.id]))
	more = VBoxContainer.new()
	profile._draw_more(more)
	check(not _has_button(more, "ui.show.hide_one"), "keep the usual single-dragon profile after restoring")
	more.free()
	profile.free()
	HerdShow._choice = choice
	HerdShow._uid = uid
	Session.state = previous


static func _has_button(root: Node, key: String) -> bool:
	for button: Button in root.find_children("*", "Button", true, false):
		if button.text == I18n.t(key) and not button.disabled:
			return true
	return false


static func _herd(count: int) -> IslandState:
	var state: IslandState = IslandState.new()
	for i: int in count:
		state.dragons.append(_dragon("D%d" % i))
	return state


static func _dragon(id: String) -> DragonState:
	var dragon: DragonState = DragonState.new()
	dragon.id = id
	dragon.age = DragonState.Age.ADULT
	return dragon
