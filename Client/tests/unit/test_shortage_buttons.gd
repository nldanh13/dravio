extends TestCase
## Chỉ còn thiếu tài nguyên thì nút khóa nhường chỗ cho nút chỉ nơi kiếm (C-16).


func _state() -> IslandState:
	return IslandCodec.decode_reply(FileAccess.get_file_as_bytes("res://tests/fixtures/battle_reply.bin"), 0).state


func _expect(root: Node, key: String, gone: String, where: String) -> void:
	var texts: Array = root.find_children("*", "Button", true, false).filter(func(node: Node) -> bool:
		return not (node as Button).disabled).map(func(node: Node) -> String: return (node as Button).text)
	check(texts.has(I18n.t(key)), "%s offers %s, got %s" % [where, key, texts])
	check(not texts.has(I18n.t(gone)), "%s still offers %s" % [where, gone])


func test_a_good_pair_without_food_leads_to_the_sources() -> void:
	var previous: IslandState = Session.state
	var state: IslandState = _state()
	Session.state = state
	state.account.tutorial_done = true
	var pair: Array[DragonState] = []
	for id: String in ["one", "two"]:
		var dragon := DragonState.new()
		dragon.id = id
		dragon.species_id = "DRG_001"
		dragon.element = Catalog.p1().species("DRG_001").element
		dragon.age = DragonState.Age.ADULT
		dragon.health = 100
		dragon.satiety = 100
		dragon.energy = 100
		pair.append(dragon)
	state.dragons = pair
	state.eggs.clear()
	var screen := BreedScreen.new()
	Session.add_child(screen)
	screen._pick("one")
	screen._pick("two")
	for id: String in ["food", "gold"]:
		state.balances[id] = 0
	equal(BreedRules.pair_block(state, pair[0], pair[1], Session.server_now()), "error.INSUFFICIENT", "only resources are missing")
	screen.render()
	_expect(screen, "ui.short.open", "ui.breed.start", "poor pair")
	for id: String in ["food", "gold"]:
		state.balances[id] = 1_000_000
	screen.render()
	_expect(screen, "ui.breed.start", "ui.short.open", "rich pair")
	screen.free()
	Session.state = previous


func test_a_skill_without_books_or_gold_leads_to_the_sources() -> void:
	var previous: IslandState = Session.state
	var state: IslandState = _state()
	Session.state = state
	var dragon: DragonState = state.dragons[0]
	dragon.task = null
	var known := DragonState.Skill.new()
	known.id = "SKL_001"
	known.level = 1
	dragon.skills = [known]
	var window := DragonScreen.new()
	window.args = {"id": dragon.id}
	var tab := DragonSkillsTab.new(window, "")
	var side := VBoxContainer.new()
	state.inventory.clear()
	tab._known_actions(side, dragon, state, known)
	_expect(side, "ui.short.open", "ui.skills.upgrade", "no books")
	side.free()
	var teacher := DragonState.new()
	teacher.species_id = dragon.species_id
	state.balances["gold"] = 0
	for ready: bool in [true, false]:
		side = VBoxContainer.new()
		tab._teach_action(side, dragon, Catalog.p1().skill(known.id), teacher, state, ready, true)
		var shown: Array[Node] = side.find_children("*", "Button", true, false)
		equal(shown.size(), 1, "one teaching button")
		equal((shown[0] as Button).disabled, not ready, "gold is not the reason when the dragon cannot learn")
		side.free()
	window.free()
	Session.state = previous
