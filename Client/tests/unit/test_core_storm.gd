extends TestCase

const NOW: int = 1_000_000


func test_the_phases_follow_the_server_times() -> void:
	var state: IslandState = _state()
	equal(CoreRules.phase(state, NOW), CoreRules.Phase.CALM)
	state.core.tend_ends_at = NOW + 15
	state.core.storm_at = NOW + 30
	state.core.ends_at = NOW + 150
	equal(CoreRules.phase(state, NOW), CoreRules.Phase.TENDING)
	equal(CoreRules.phase(state, NOW + 15), CoreRules.Phase.WARNING)
	equal(CoreRules.phase_ends_at(state, NOW + 15), NOW + 30)
	equal(CoreRules.phase(state, NOW + 30), CoreRules.Phase.STORM)
	check(TodoRules.items(state, NOW + 30)[0].kind == TodoRules.Kind.STORM, "a storm comes first")
	equal(CoreRules.phase(state, NOW + 150), CoreRules.Phase.RECOVERY, "before the server's push arrives")
	equal(CoreRules.phase_ends_at(state, NOW + 150), NOW + 210)
	equal(CoreRules.phase(state, NOW + 210), CoreRules.Phase.CALM)
	state.core.enabled = false
	equal(CoreRules.phase(state, NOW + 30), CoreRules.Phase.CLOSED)
	for phase: CoreRules.Phase in CoreRules.Phase.values() as Array[CoreRules.Phase]:
		check(I18n.has_key(CoreRules.phase_key(phase)), CoreRules.phase_key(phase))


func test_who_can_tend_and_defend() -> void:
	var state: IslandState = _state()
	var dragon: DragonState = state.dragons[0]
	equal(CoreRules.tender_block(dragon, NOW), "")
	dragon.satiety = 0
	equal(CoreRules.tender_block(dragon, NOW), I18n.t("ui.core.needs_food"))
	equal(CoreRules.defender_block(dragon, NOW), "", "a hungry dragon may still fight")
	state.core.stage_id = "PVE_001"
	state.core.storm_at = NOW
	equal(CoreRules.defend_payload(state, CoreRules.suggested(state, NOW)), "storm_at=%d&dragon_ids=a" % NOW)
	dragon.age = DragonState.Age.BABY
	check(CoreRules.suggested(state, NOW).is_empty(), "a baby stays home")


static func _state() -> IslandState:
	var state: IslandState = IslandState.new()
	state.account.tutorial_done = true
	state.core.enabled = true
	var dragon: DragonState = DragonState.new()
	dragon.id = "a"
	dragon.age = DragonState.Age.ADULT
	dragon.energy = 100
	dragon.health = 100
	dragon.satiety = 100
	state.dragons.append(dragon)
	return state
