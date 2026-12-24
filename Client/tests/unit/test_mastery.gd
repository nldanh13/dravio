extends TestCase


func test_levels_follow_the_table_up_to_the_cap_of_the_body() -> void:
	equal(MasteryRules.level_at(99), 0)
	equal(MasteryRules.level_at(100), 1)
	equal(MasteryRules.level_at(10000), 10)
	equal(MasteryRules.needed(2), 400)
	equal(MasteryRules.bonus(6), 12)
	var state: IslandState = IslandState.new()
	var dragon: DragonState = _dragon("a", "fire")
	equal(MasteryRules.level(dragon, state), 0, "a dragon that never fought")
	state.mastery["a"] = 4900
	equal(MasteryRules.level(dragon, state), 6, "six at most before it evolves")
	dragon.form = "EVO_001"
	equal(MasteryRules.level(dragon, state), 7)


func test_only_dragons_of_one_element_help_each_other() -> void:
	var team: Array[DragonState] = [_dragon("a", "fire"), _dragon("b", "water"), _dragon("c", "fire")]
	var groups: Array[MasteryRules.Synergy] = MasteryRules.synergies(team)
	equal(groups.size(), 1, "one water dragon alone gains nothing")
	equal([groups[0].element, groups[0].count, groups[0].percent], ["fire", 2, 3])
	team.append(_dragon("d", "water"))
	team.append(_dragon("e", "fire"))
	groups = MasteryRules.synergies(team)
	equal([groups[0].percent, groups[1].percent], [5, 3], "each element on its own")


func _dragon(id: String, element: String) -> DragonState:
	var dragon: DragonState = DragonState.new()
	dragon.id = id
	dragon.element = element
	return dragon
