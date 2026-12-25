extends TestCase
## Con nào cất cánh, con nào hạ cánh.


func test_only_expeditions_take_off_and_land() -> void:
	var before: IslandState = _state({"A": "", "B": "expedition", "C": "expedition", "D": ""})
	var after: IslandState = _state({"A": "expedition", "B": "", "C": "expedition", "D": "production", "NEW": "expedition"})
	equal(TripFlights.moves(before, after), {"A": true, "B": false} as Dictionary[String, bool])


static func _state(jobs: Dictionary[String, String]) -> IslandState:
	var state: IslandState = IslandState.new()
	for id: String in jobs:
		var dragon: DragonState = DragonState.new()
		dragon.id = id
		if not jobs[id].is_empty():
			dragon.task = DragonState.Task.new()
			dragon.task.kind = jobs[id]
		state.dragons.append(dragon)
	return state
