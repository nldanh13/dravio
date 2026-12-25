extends TestCase
## Con nào cất cánh, con nào hạ cánh.


func test_only_expeditions_take_off_and_land() -> void:
	var before: IslandState = _state({"A": "", "B": "expedition", "C": "expedition", "D": ""})
	var after: IslandState = _state({"A": "expedition", "B": "", "C": "expedition", "D": "production", "NEW": "expedition"})
	equal(TripFlights.moves(before, after), {"A": true, "B": false} as Dictionary[String, bool])


func test_reduced_motion_cancels_waiting_and_airborne_dragons() -> void:
	var previous := Settings.reduced_motion
	for started: bool in [false, true]:
		Settings.reduced_motion = false
		var before := _state({"A": "expedition", "B": ""})
		var after := _state({"A": "", "B": "expedition"})
		var viewport := SubViewport.new()
		Settings.add_child(viewport)
		var camera := IslandCamera.new()
		viewport.add_child(camera)
		camera.make_current()
		var herd: Dictionary[String, DragonView] = {}
		for dragon: DragonState in after.dragons:
			dragon.species_id = "DRG_001"
			var view := DragonView.new(dragon, IslandCamera.CENTER, IslandPaths.new(), herd)
			herd[dragon.id] = view
			viewport.add_child(view)
		var flights := TripFlights.new(herd)
		viewport.add_child(flights)
		flights.note(before, after)
		equal(flights._waiting.size(), 2, "one return and one departure")
		if started:
			flights.play()
			Settings.changed.emit()
			equal(flights.get_child_count(), 2, "other settings keep both flights")
			check(not herd["A"].visible, "hide the dragon during landing")
		Settings.reduced_motion = true
		Settings.changed.emit()
		check(herd["A"].visible, "restore the grounded dragon immediately")
		for actor: Node in flights.get_children():
			check(actor.is_queued_for_deletion(), "discard airborne and delayed actors")
		Settings.reduced_motion = false
		Settings.changed.emit()
		var count := flights.get_child_count()
		flights.play()
		equal(flights.get_child_count(), count, "do not replay a canceled trip")
		flights.note(before, after)
		flights.play()
		equal(flights.get_child_count(), count + 2, "new expeditions still animate")
		viewport.free()
	Settings.reduced_motion = previous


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
