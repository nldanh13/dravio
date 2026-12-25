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
