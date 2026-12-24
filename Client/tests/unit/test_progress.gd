extends TestCase


func test_next_level_stops_at_the_top() -> void:
	var state: IslandState = _island(4)
	equal(ProgressRules.next_level(state), 5)
	state.account.hq_level = 25
	equal(ProgressRules.next_level(state), 0)
	equal(ProgressRules.needs(state).size(), 0)


func test_needs_follow_the_purse() -> void:
	var state: IslandState = _island(4)
	check(not ProgressRules.needs(state)[0].met, "an empty purse is not enough")
	var cost: Dictionary[String, int] = ProgressRules.step(5).cost
	check(not cost.is_empty(), "level 5 has a price")
	for resource: String in cost:
		state.balances[resource] = cost[resource]
	check(ProgressRules.needs(state)[0].met, "the exact price is enough")


func test_unlocks_of_a_level() -> void:
	var state: IslandState = _island(9)
	var lines: String = _text(10, state)
	check(lines.contains(I18n.t("ui.progress.u.building", {"name": I18n.name_of(Catalog.p1().building("BLD_010").name)})), "the crystal mine opens at 10")
	check(lines.contains(I18n.t("ui.progress.u.second", {"name": I18n.name_of(Catalog.p1().building("BLD_004").name)})), "so does the second farm")
	check(lines.contains(I18n.t("ui.progress.u.expansion", {"n": "48"})), "and more land")


func test_closed_features_are_not_promised() -> void:
	var state: IslandState = _island(9)
	var academy: String = I18n.t("ui.progress.u.building", {"name": I18n.name_of(Catalog.p1().building(ResearchCatalog.ACADEMY).name)})
	var level: int = Catalog.p1().building(ResearchCatalog.ACADEMY).unlock_hq
	var before: int = ProgressRules.unlocks(level, state).size()
	check(not _text(level, state).contains(academy), "research is closed")
	state.research.enabled = true
	state.world.enabled = true
	check(_text(level, state).contains(academy), "research is open")
	check(ProgressRules.unlocks(level, state).size() > before + 1, "topics and places are counted too")


## Màn 1 tới 5 mở từ cấp 1–3, nhưng nút PvE chỉ hiện ở cấp 3.
func test_stages_wait_for_the_button() -> void:
	var state: IslandState = _island(1)
	var first: String = I18n.t("ui.progress.u.pve", {"name": PveCatalog.p1().stages[0].title()})
	check(not _text(2, state).contains(first), "nothing to fight at level 2")
	check(_text(3, state).contains(first), "the first stage comes with the button")


func test_every_level_opens_something() -> void:
	var state: IslandState = _island(1)
	for level: int in range(2, 26):
		check(not ProgressRules.unlocks(level, state).is_empty(), "level %d" % level)


static func _text(level: int, state: IslandState) -> String:
	var out: PackedStringArray = []
	for unlock: ProgressRules.Unlock in ProgressRules.unlocks(level, state):
		out.append(unlock.text)
	return "\n".join(out)


static func _island(hq: int) -> IslandState:
	var state: IslandState = IslandState.new()
	state.account.hq_level = hq
	state.account.tutorial_done = true
	return state
