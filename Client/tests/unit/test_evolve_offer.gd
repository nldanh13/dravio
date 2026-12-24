extends TestCase


func test_offer_only_creates_the_button_it_shows() -> void:
	var previous: IslandState = Session.state
	var state := IslandState.new()
	Session.state = state
	var dragon := DragonState.new()
	dragon.id = "a"
	dragon.species_id = "DRG_003"
	state.dragons.append(dragon)
	var window := DragonScreen.new()
	var tab := DragonEvolveTab.new(window)
	_check_action(tab, dragon, state, "ui.hatch.go_pve", false)
	dragon.task = DragonState.Task.new()
	dragon.task.kind = WorkRules.KIND
	_check_action(tab, dragon, state, "ui.work.recall", false)
	dragon.task = null
	dragon.level = 15
	_check_action(tab, dragon, state, "ui.evo.start", true)
	state.evolution = EvolutionRules.Running.new()
	_check_action(tab, dragon, state, "ui.queue.add", true)
	window.free()
	Session.state = previous


func _check_action(tab: DragonEvolveTab, dragon: DragonState, state: IslandState, key: String, disabled: bool) -> void:
	var before: int = Node.get_orphan_node_ids().size()
	var main := VBoxContainer.new()
	tab._offer(main, dragon, EvolutionRules.branches(dragon.species_id)[0], state)
	var actions: Array[Node] = main.find_children("*", "Button", true, false)
	equal(actions.size(), 1, key + " visible actions")
	if actions.size() == 1:
		var button := actions[0] as Button
		equal(button.text, I18n.t(key), key)
		equal(button.disabled, disabled, key)
	main.free()
	equal(Node.get_orphan_node_ids().size(), before, key + " leaked nodes")
