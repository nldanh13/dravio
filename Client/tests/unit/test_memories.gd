extends TestCase


func test_newest_first_and_born_last() -> void:
	var state: IslandState = IslandState.new()
	var dragon: DragonState = DragonState.new()
	dragon.id = "a"
	dragon.born_at = 10
	for id: String in ["a", "b", "a"]:
		var moment: DragonMoment = DragonMoment.new()
		moment.dragon_id = id
		moment.kind = "wins"
		moment.count = 1 + 9 * state.memories.size()
		state.memories.append(moment)
	var mine: Array[DragonMoment] = MemoryRules.of(dragon, state)
	equal(mine.map(func(moment: DragonMoment) -> String: return moment.kind), ["wins", "wins", "born"])
	check(MemoryRules.text(mine[0]) != MemoryRules.text(mine[1]), "the first win has its own words")
	equal(MemoryRules.record(dragon, state), "", "no battle yet")
	state.battles_won["a"] = 99
	var rookie: String = MemoryRules.record(dragon, state)
	state.battles_won["a"] = 100
	check(not rookie.contains("Cựu binh") and MemoryRules.record(dragon, state).contains("Cựu binh"), "a veteran from the hundredth win")
