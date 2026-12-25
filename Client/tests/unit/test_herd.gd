extends TestCase


func test_sorting() -> void:
	var herd: Array[DragonState] = [_dragon("a", 3, "Rare"), _dragon("b", 9, "Common"), _dragon("c", 9, "Rare")]
	herd[0].born_at = 50
	herd[1].satiety = 5
	equal(_ids(herd, "level"), "c,b,a", "rarity breaks a tie")
	equal(_ids(herd, "rarity"), "c,a,b")
	equal(_ids(herd, "newest"), "a,c,b")
	equal(_ids(herd, "care"), "b,c,a", "the hungry one first")


func test_filters_combine() -> void:
	var herd: Array[DragonState] = [_dragon("a", 1, "Common"), _dragon("b", 2, "Common"), _dragon("c", 3, "Common")]
	herd[0].element = "water"
	herd[1].satiety = 5
	herd[2].task = DragonState.Task.new()
	var filter: HerdRules.Filter = HerdRules.Filter.new()
	equal(filter.count(), 0)
	filter.elements = ["fire"]
	equal(_names(HerdRules.view(herd, filter)), "c,b")
	filter.states = ["idle"]
	equal(_names(HerdRules.view(herd, filter)), "b", "both groups must match")
	filter.states = ["idle", "busy"]
	equal(_names(HerdRules.view(herd, filter)), "c,b", "either state will do")
	equal(filter.count(), 3)
	filter.clear()
	equal(HerdRules.view(herd, filter).size(), 3)


func test_search_ignores_accents() -> void:
	var herd: Array[DragonState] = [_dragon("a", 1, "Common"), _dragon("b", 2, "Common")]
	herd[0].nickname = "Đốm Lửa"
	var filter: HerdRules.Filter = HerdRules.Filter.new()
	filter.query = " dom LUA "
	equal(_names(HerdRules.view(herd, filter)), "a")
	filter.query = I18n.t("element.fire")
	equal(HerdRules.view(herd, filter).size(), 2, "elements can be searched too")


func test_one_badge_a_card() -> void:
	var dragon: DragonState = _dragon("a", 1, "Common")
	equal(HerdRules.badge(dragon), "")
	dragon.evolving = true
	dragon.energy = 5
	equal(HerdRules.badge(dragon), "ui.badge.tired")
	dragon.satiety = 5
	equal(HerdRules.badge(dragon), "ui.badge.hungry")


func test_favorites() -> void:
	var state: IslandState = IslandState.new()
	state.dragons = [_dragon("a", 1, "Common"), _dragon("b", 2, "Common")]
	state.preserved = [_dragon("c", 3, "Common")]
	state.account.representative_dragon_id = "a"
	state.favorites = {"b": true, "c": true}
	equal(_names(RosterRules.favorites(state)), "b,c", "the sanctuary counts too")
	equal(RosterRules.release_block(state, state.dragons[1]), "ui.release.favorite", "a star guards the dragon")
	state.favorites.clear()
	equal(RosterRules.release_block(state, state.dragons[1]), "")


static func _dragon(id: String, level: int, rarity: String) -> DragonState:
	var dragon: DragonState = DragonState.new()
	dragon.id = id
	dragon.level = level
	dragon.rarity = rarity
	dragon.element = "fire"
	dragon.satiety = 80
	dragon.energy = 80
	return dragon


func test_only_a_released_dragon_is_said_goodbye_to() -> void:
	var before: IslandState = IslandState.new()
	before.dragons = [_dragon("a", 1, "Common"), _dragon("b", 2, "Common")]
	before.preserved = [_dragon("c", 3, "Common")]
	var after: IslandState = IslandState.new()
	after.dragons = [before.dragons[0], before.preserved[0]]
	after.preserved = [before.dragons[1]]
	check(HerdRules.departed(before, after) == null, "moving to the Sanctuary and back is no farewell")
	after.preserved = []
	equal(HerdRules.departed(before, after).id, "b")


static func _ids(herd: Array[DragonState], sort: String) -> String:
	var filter: HerdRules.Filter = HerdRules.Filter.new()
	filter.sort = sort
	return _names(HerdRules.view(herd, filter))


static func _names(herd: Array[DragonState]) -> String:
	var out: PackedStringArray = []
	for dragon: DragonState in herd:
		out.append(dragon.id)
	return ",".join(out)
